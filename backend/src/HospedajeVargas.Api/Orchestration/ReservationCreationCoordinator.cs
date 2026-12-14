using System.Globalization;
using Hv.Billing.Contracts;
using Hv.BuildingBlocks.Events;
using Hv.BuildingBlocks.Transactions;
using Hv.Identity.Contracts;
using Hv.Reporting.Contracts;
using Hv.Reservations.Application;
using Hv.Reservations.Contracts;
using Hv.Rooms.Contracts;
using Hv.Website.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
namespace HospedajeVargas.Api.Orchestration;
public sealed class UnknownOperationalEligibility : IOperationalEligibility
{
    public Task LockAsync(Guid roomId,DateOnly arrival,DateOnly departure,CancellationToken ct)=>Task.CompletedTask;
    public Task<bool?> AllowsAsync(Guid roomId,DateOnly arrival,DateOnly departure,DateTimeOffset effectiveNow,CancellationToken ct)=>Task.FromResult<bool?>(null);
}
public sealed class ReservationCreationCoordinator(NpgsqlConnection connection,DbContext[] contexts,IIdentityFacade identity,
    IRoomsFacade rooms,IPricingFacade pricing,IQuoteFacade quotes,IWebsiteFacade website,IOperationalEligibility operational,
    IExpiryStore expiry,IAuditWriter audit,OutboxStore outbox) : IReservationCreationCoordinator
{
    private RoomView? lockedRoom;
    public async Task<CreateReservationResult> ExecuteAsync(ReservationActor actor,CreateReservation request,bool staff,Func<DateTimeOffset,CancellationToken,Task<CreateReservationResult>> work,CancellationToken ct)
    {
        for(var attempt=0;attempt<3;attempt++)
        {
            try
            {
                var result=await AttemptAsync(actor,request,staff,work,ct);
                if(result.Status is 400 or 403 or 409 or 503)
                    await AuditRejection(actor,request.RoomId,result.Status switch {403=>AuditAction.AUTHORIZATION_DENIED,503=>AuditAction.OPERATION_FAILED,_=>AuditAction.VALIDATION_REJECTED},ct);
                return result;
            }
            catch(PostgresException e) when(e.SqlState is "40001" or "40P01" or "55P03")
            {
                if(attempt==2) {await AuditRejection(actor,request.RoomId,AuditAction.OPERATION_FAILED,ct);return new(503);}
                await Task.Delay(Random.Shared.Next(20,81),ct);
            }
            catch(InvalidOperationException e) when(e.InnerException is PostgresException { SqlState: "55P03" })
            {
                if(attempt==2) {await AuditRejection(actor,request.RoomId,AuditAction.OPERATION_FAILED,ct);return new(503);}
                await Task.Delay(Random.Shared.Next(20,81),ct);
            }
            catch(ReservationFault e) when(e.Status is 401 or 403)
            {
                await AuditRejection(actor,request.RoomId,AuditAction.AUTHORIZATION_DENIED,ct);throw;
            }
        }
        return new(503);
    }
    private async Task AuditRejection(ReservationActor actor,Guid room,AuditAction action,CancellationToken ct)
    {
        if(Enum.TryParse<AuditRole>(actor.Role,out var role) && actor.Id!=Guid.Empty && actor.CorrelationId!=Guid.Empty && room!=Guid.Empty)
            await audit.AppendRejectionAsync(new(actor.Id,role,action,room,actor.CorrelationId),ct);
    }
    private async Task<CreateReservationResult> AttemptAsync(ReservationActor actor,CreateReservation request,bool staff,Func<DateTimeOffset,CancellationToken,Task<CreateReservationResult>> work,CancellationToken ct)
    {
        var discovered=await FindRoom(request.RoomId,ct);if(discovered is null)return new(404);
        if(connection.State!=System.Data.ConnectionState.Open)await connection.OpenAsync(ct);
        CreateReservationResult result=new(503);
        try
        {
            await SharedUnitOfWork.ExecuteAsync(connection,contexts,async t=>
            {
                await using(var limits=new NpgsqlCommand("SET LOCAL lock_timeout='2s'; SET LOCAL statement_timeout='5s'",connection,Transaction()))await limits.ExecuteNonQueryAsync(t);
                await identity.LockAccountsAsync([actor.Id],t);var session=await identity.ValidateSessionAsync(actor.Id,actor.SessionId,t);
                if(session is null)throw new ReservationFault(401);
                if(session.Role!=actor.Role || (staff?session.Role is not ("ADMIN" or "RECEPTIONIST"):session.Role!="CUSTOMER"))throw new ReservationFault(403);
                await rooms.LockTypesAsync([discovered.TypeId],t);await pricing.LockRatesAsync(discovered.TypeId,t);
                try {await rooms.LockRoomForTypeAsync(request.RoomId,discovered.TypeId,t);}
                catch(InventoryException e) when(e.Status is 404 or 409) {throw new ReservationFault(e.Status);}
                lockedRoom=await FindRoom(request.RoomId,t);
                if(lockedRoom is null || lockedRoom.TypeId!=discovered.TypeId)throw new ReservationFault(409);
                var pending=await expiry.LockPendingAsync(request.RoomId,t);
                await operational.LockAsync(request.RoomId,request.Arrival,request.Departure,t);
                await website.LockPolicyAsync(t);
                var finalSession=await identity.ValidateSessionAsync(actor.Id,actor.SessionId,t);
                if(finalSession is null)throw new ReservationFault(401);
                if(finalSession.Role!=actor.Role)throw new ReservationFault(403);
                var now=await expiry.EffectiveNowAsync(t);
                foreach(var candidate in pending.Where(x=>x.ExpiresAt<=now))
                {
                    await expiry.ExpireAsync(candidate,now,t);var correlation=Guid.NewGuid();
                    var recipients=candidate.OwnerId is Guid owner ? new[]{owner,candidate.RegisteredBy}.Distinct().ToArray() : new[]{candidate.RegisteredBy};
                    await outbox.AppendAsync(OutboxProducer.Reservations,connection,Transaction(),new(Guid.NewGuid(),OutboxEventType.ReservationExpired,
                        now,candidate.Id,correlation,new(RoomId:request.RoomId),recipients),t);
                    await audit.AppendSuccessAsync(new(null,AuditRole.SYSTEM,AuditAction.RESERVATION_EXPIRED,candidate.Id,correlation),t);
                }
                result=await work(now,t);
            },ct);
        }
        catch(PostgresException e) when(e.SqlState=="23P01" && e.ConstraintName=="ex_room_allocation") {return new(409,ProblemCode:"ROOM_UNAVAILABLE");}
        return result;
    }
    private NpgsqlTransaction Transaction()=>(NpgsqlTransaction)contexts[0].Database.CurrentTransaction!.GetDbTransaction();
    private async Task<RoomView?> FindRoom(Guid id,CancellationToken ct)
    {
        for(var page=1;;page++)
        {
            var result=await rooms.RoomsAsync(new(page,50,null,null),ct);var room=result.Items.FirstOrDefault(x=>x.Id==id);
            if(room!=null)return room;if((long)page*50>=result.Total)return null;
        }
    }
    public async Task<bool?> AllowsAsync(CreateReservation input,bool staff,DateTimeOffset now,CancellationToken ct)
    {
        var room=lockedRoom ?? throw new InvalidOperationException("Habitación no bloqueada.");
        if(!room.Active || (!staff && !room.Published) || input.Guests>room.Capacity)return false;
        var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime);
        if(input.Arrival<today || input.Arrival>today.AddDays(365))return false;
        if(input.Arrival==today && (room.Occupancy!="LIBRE" || room.Cleaning!="LIMPIA"))return false;
        return await operational.AllowsAsync(room.Id,input.Arrival,input.Departure,now,ct);
    }
    public async Task<AcceptedTerms> ValidateQuoteAsync(ReservationActor actor,CreateReservation input,bool staff,DateTimeOffset now,CancellationToken ct)
    {
        try
        {
            var q=await quotes.ValidateAtAsync(input.QuoteToken,new(input.RoomId,input.Arrival,input.Departure,input.Guests),staff?"STAFF":"PUBLIC",staff?actor.Id:null,now,ct);
            return new(q.TypeId,q.Total,q.PolicyVersion,q.PolicyTextRevision,q.Nights.Select(n=>new AcceptedNight(n.Date,n.Amount,n.Kind,n.RateId)).ToArray());
        }
        catch(PricingFault e){throw new ReservationFault(e.Status);}
    }
    public async Task<AvailabilityQuote?> NewQuoteAsync(ReservationActor actor,CreateReservation input,bool staff,CancellationToken ct)
    {
        try
        {
            var q=await quotes.QuoteAsync(new(input.RoomId,input.Arrival,input.Departure,input.Guests),staff?"STAFF":"PUBLIC",staff?actor.Id:null,ct);var s=q.Snapshot;
            return new(s.RoomId,s.Arrival,s.Departure,s.Guests,"PEN",s.Nights.Select(n=>new AvailabilityNight(n.Date,n.Amount.ToString("F2",CultureInfo.InvariantCulture),n.Kind,n.RateId,n.RateVersion)).ToArray(),
                s.Total.ToString("F2",CultureInfo.InvariantCulture),s.PolicyVersion,s.PolicyTextRevision,s.PolicyText,q.Token);
        }
        catch(PricingFault){return null;}
    }
    public Task AuditCreatedAsync(ReservationActor actor,Guid resource,CancellationToken ct)=>
        audit.AppendSuccessAsync(new(actor.Id,Enum.Parse<AuditRole>(actor.Role),AuditAction.RESOURCE_CHANGED,resource,actor.CorrelationId),ct);
}
