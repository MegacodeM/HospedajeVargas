using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.Json;
using Hv.Reservations.Contracts;
namespace Hv.Reservations.Application;
public sealed record AcceptedNight(DateOnly Date,decimal Amount,string Kind,Guid RateId);
public sealed record AcceptedTerms(Guid TypeId,decimal Total,string PolicyVersion,long PolicyRevision,IReadOnlyList<AcceptedNight> Nights);
public sealed record IdempotentResult(byte[] Fingerprint,ReservationView Result);
public interface IReservationCreateStore
{
    Task<bool> OverlapsAsync(Guid room,DateOnly arrival,DateOnly departure,CancellationToken ct);
    Task<bool> OverlapsAtAsync(Guid room,DateOnly arrival,DateOnly departure,DateTimeOffset now,CancellationToken ct);
    Task<ReservationView> InsertAsync(ReservationActor actor,CreateReservation input,AcceptedTerms terms,DateTimeOffset now,CancellationToken ct);
}
public interface IReservationIdempotency
{
    Task<IdempotentResult?> ReplayAsync(Guid actor,string operation,Guid key,CancellationToken ct);
    Task SaveAsync(Guid actor,string operation,Guid key,byte[] fingerprint,ReservationView result,DateTimeOffset now,CancellationToken ct);
}
public interface IReservationCreationCoordinator
{
    Task<CreateReservationResult> ExecuteAsync(ReservationActor actor,CreateReservation request,bool staff,Func<DateTimeOffset,CancellationToken,Task<CreateReservationResult>> work,CancellationToken ct);
    Task<bool?> AllowsAsync(CreateReservation input,bool staff,DateTimeOffset now,CancellationToken ct);
    Task<AcceptedTerms> ValidateQuoteAsync(ReservationActor actor,CreateReservation input,bool staff,DateTimeOffset now,CancellationToken ct);
    Task<AvailabilityQuote?> NewQuoteAsync(ReservationActor actor,CreateReservation input,bool staff,CancellationToken ct);
    Task AuditCreatedAsync(ReservationActor actor,Guid resource,CancellationToken ct);
}
public sealed class ReservationCreation(IReservationCreateStore store,IReservationIdempotency idempotency,IReservationCreationCoordinator tx) : IReservationsWriter
{
    private static string Text(string? value,int max)
    {
        var s=value?.Trim();if(string.IsNullOrWhiteSpace(s) || s.Length>max || s.Any(char.IsControl))throw new ReservationFault(400);return s;
    }
    public Task<CreateReservationResult> CreateAsync(ReservationActor actor,Guid key,CreateReservation input,bool staff,CancellationToken ct)
    {
        if(actor.Id==Guid.Empty || actor.SessionId==Guid.Empty)throw new ReservationFault(401);
        if(staff ? actor.Role is not ("ADMIN" or "RECEPTIONIST") : actor.Role!="CUSTOMER")throw new ReservationFault(403);
        if(key==Guid.Empty || input.RoomId==Guid.Empty || input.Guests is <1 or >100 || input.Departure.DayNumber-input.Arrival.DayNumber is <1 or >30 || string.IsNullOrWhiteSpace(input.QuoteToken) || input.QuoteToken.Length>32000 || input.Contact is null)throw new ReservationFault(400);
        var email=input.Contact.Email?.Trim();var phone=input.Contact.Phone?.Trim();
        if(email is not null && (email.Length>254 || !new EmailAddressAttribute().IsValid(email) || email.Any(char.IsControl)))throw new ReservationFault(400);
        if(phone is not null && (phone.Length is <1 or >30 || !phone.Any(char.IsAsciiDigit) || phone.Any(c=>!char.IsAsciiDigit(c) && !" +()-".Contains(c))))throw new ReservationFault(400);
        if(email is null && phone is null)throw new ReservationFault(400);
        var guest=Text(input.GuestName,120);var contact=staff?Text(input.ContactName,120):guest;
        if(staff ? input.Channel is not ("PRESENCIAL" or "TELEFONICO") : input.Channel is not null || input.ContactName is not null)throw new ReservationFault(400);
        var normalized=input with {GuestName=guest,ContactName=contact,Contact=new(email,phone),Channel=staff?input.Channel:"WEB"};
        var fingerprint=SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(normalized));var operation=staff?"reservation.staff.create":"reservation.web.create";
        return tx.ExecuteAsync(actor,normalized,staff,async(now,t)=>
        {
            var previous=await idempotency.ReplayAsync(actor.Id,operation,key,t);
            if(previous!=null) return CryptographicOperations.FixedTimeEquals(previous.Fingerprint,fingerprint) ? new(201,previous.Result,true) : new(409,ProblemCode:"IDEMPOTENCY_KEY_REUSED");
            var allowed=await tx.AllowsAsync(normalized,staff,now,t);if(allowed is null)return new(503);if(!allowed.Value)return new(409,ProblemCode:"ROOM_UNAVAILABLE");
            if(await store.OverlapsAsync(normalized.RoomId,normalized.Arrival,normalized.Departure,t))return new(409,ProblemCode:"ROOM_UNAVAILABLE");
            AcceptedTerms terms;
            try{terms=await tx.ValidateQuoteAsync(actor,normalized,staff,now,t);}
            catch(ReservationFault e) when(e.Status==409)
            {
                var replacement=await tx.NewQuoteAsync(actor,normalized,staff,t);
                return replacement is null ? new(503) : new(409,NewQuote:replacement,ProblemCode:"QUOTE_CHANGED");
            }
            catch(ReservationFault e) when(e.Status is 400 or 503){return new(e.Status);}
            var result=await store.InsertAsync(actor,normalized,terms,now,t);
            await idempotency.SaveAsync(actor.Id,operation,key,fingerprint,result,now,t);
            await tx.AuditCreatedAsync(actor,result.Id,t);return new(201,result);
        },ct);
    }
}
