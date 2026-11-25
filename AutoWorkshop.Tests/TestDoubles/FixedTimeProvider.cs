namespace AutoWorkshop.Tests.TestDoubles;

/// <summary>
/// Deterministic <see cref="TimeProvider"/> test double returning a fixed UTC timestamp.
/// </summary>
public sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _utcNow;

    public FixedTimeProvider(int year, int month = 6, int day = 15)
        : this(new DateTimeOffset(year, month, day, 12, 0, 0, TimeSpan.Zero))
    {
    }

    public FixedTimeProvider(DateTimeOffset utcNow)
    {
        _utcNow = utcNow;
    }

    public override DateTimeOffset GetUtcNow() => _utcNow;
}
