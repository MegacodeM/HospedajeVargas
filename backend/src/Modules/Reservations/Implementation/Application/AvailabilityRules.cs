using Hv.Reservations.Contracts;
namespace Hv.Reservations.Application;
public static class AvailabilityRules
{
    public static bool Eligible(AvailabilityCandidate room,DateOnly arrival,DateOnly today,int guests,bool staff)
    {
        if(!room.Active || (!staff && !room.Published) || guests>room.Capacity)return false;
        return arrival!=today || (room.Occupancy=="LIBRE" && room.Cleaning=="LIMPIA");
    }
}
