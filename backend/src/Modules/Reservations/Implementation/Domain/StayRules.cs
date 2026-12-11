namespace Hv.Reservations.Domain;

public static class StayRules
{
    public static bool CheckInAllowed(DateTimeOffset instant, DateOnly arrival, TimeOnly checkInFrom)
    {
        var local = TimeZoneInfo.ConvertTime(instant, TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime;
        return DateOnly.FromDateTime(local) == arrival && TimeOnly.FromDateTime(local) >= checkInFrom;
    }
}
