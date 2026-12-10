namespace Hv.BuildingBlocks.Persistence;

public static class SchemaNames
{
    public static readonly IReadOnlyList<string> All = Array.AsReadOnly(new[]
        { "identity", "rooms", "reservations", "billing", "notifications", "reporting", "website" });
}
