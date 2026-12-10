namespace Hv.BuildingBlocks.Time;

public interface IClock { DateTimeOffset UtcNow { get; } }
public sealed class SystemClock(TimeProvider provider) : IClock
{
    public DateTimeOffset UtcNow => provider.GetUtcNow();
}
