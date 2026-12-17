namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Time provider with a fixed clock that moves only when advanced and a configurable local time zone.</summary>
internal sealed class ZonedTimeProvider(DateTimeOffset utcNow, TimeZoneInfo zone) : TimeProvider
{
    private DateTimeOffset _utcNow = utcNow;

    public override TimeZoneInfo LocalTimeZone => zone;

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public void Advance(TimeSpan amount) => _utcNow += amount;
}
