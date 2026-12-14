namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Fixed-time provider in UTC, so formatted timestamps do not depend on the machine time zone.</summary>
internal sealed class FakeTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => utcNow;
}
