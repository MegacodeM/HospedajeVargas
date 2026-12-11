namespace Hv.Reservations.Domain;

public static class CancellationRules
{
    private static DateTime Lima(DateTimeOffset instant)=>TimeZoneInfo.ConvertTime(instant,TimeZoneInfo.FindSystemTimeZoneById("America/Lima")).DateTime;
    public static bool BeforeCheckIn(DateTimeOffset instant,DateOnly arrival,TimeOnly checkIn)=>Lima(instant)<arrival.ToDateTime(checkIn);
    public static bool NoShowAllowed(DateTimeOffset instant,DateOnly arrival)=>DateOnly.FromDateTime(Lima(instant))>arrival;
}
