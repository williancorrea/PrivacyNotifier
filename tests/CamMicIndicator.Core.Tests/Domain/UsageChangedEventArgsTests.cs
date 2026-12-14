using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Tests.Domain;

public class UsageChangedEventArgsTests
{
    [Fact]
    public void Given_Usages_When_Create_Then_ExposesSameList()
    {
        IReadOnlyList<DeviceUsage> active = [];

        var args = new UsageChangedEventArgs(active);

        Assert.Same(active, args.Active);
    }

    [Fact]
    public void Given_NullUsages_When_Create_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new UsageChangedEventArgs(null!));
    }
}
