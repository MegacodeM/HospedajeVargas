using Hv.Reservations.Contracts;
using Hv.Reservations.Domain;
namespace Hv.Reservations.Application;
public sealed class CancellationPolicyRules : ICancellationRules
{
    public bool BeforeCheckIn(DateTimeOffset instant,DateOnly arrival,TimeOnly checkIn)=>CancellationRules.BeforeCheckIn(instant,arrival,checkIn);
    public bool NoShowAllowed(DateTimeOffset instant,DateOnly arrival)=>CancellationRules.NoShowAllowed(instant,arrival);
}
