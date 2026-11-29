namespace AutoWorkshop.Tests.TestDoubles;

// Rögzített dátumot visszaadó TimeProvider a tesztekhez (így nem romlanak el évváltáskor)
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
