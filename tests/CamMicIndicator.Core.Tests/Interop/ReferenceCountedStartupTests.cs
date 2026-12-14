using CamMicIndicator.Core.Interop;

namespace CamMicIndicator.Core.Tests.Interop;

public class ReferenceCountedStartupTests
{
    private int _startups;
    private int _shutdowns;

    private ReferenceCountedStartup Create() => new(() => _startups++, () => _shutdowns++);

    [Fact]
    public void Given_NullStartup_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ReferenceCountedStartup(null!, () => { }));
    }

    [Fact]
    public void Given_NullShutdown_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ReferenceCountedStartup(() => { }, null!));
    }

    [Fact]
    public void Given_NoLease_When_Created_Then_DoesNotRunAnything()
    {
        var startup = Create();

        Assert.Equal(0, startup.Count);
        Assert.Equal(0, _startups);
        Assert.Equal(0, _shutdowns);
    }

    [Fact]
    public void Given_FirstAcquire_When_Acquired_Then_RunsStartupOnce()
    {
        var startup = Create();

        using var lease = startup.Acquire();

        Assert.Equal(1, _startups);
        Assert.Equal(1, startup.Count);
    }

    [Fact]
    public void Given_ActiveLease_When_AcquiredAgain_Then_DoesNotRunStartupAgain()
    {
        var startup = Create();

        using var first = startup.Acquire();
        using var second = startup.Acquire();

        Assert.Equal(1, _startups);
        Assert.Equal(2, startup.Count);
    }

    [Fact]
    public void Given_TwoLeases_When_AllDisposed_Then_RunsShutdownExactlyOnce()
    {
        var startup = Create();
        var first = startup.Acquire();
        var second = startup.Acquire();

        first.Dispose();
        Assert.Equal(0, _shutdowns);
        second.Dispose();

        Assert.Equal(1, _shutdowns);
        Assert.Equal(0, startup.Count);
    }

    [Fact]
    public void Given_DisposedLease_When_DisposedAgain_Then_ReleasesOnlyOnce()
    {
        var startup = Create();
        var first = startup.Acquire();
        using var second = startup.Acquire();

        first.Dispose();
        first.Dispose();

        Assert.Equal(1, startup.Count);
        Assert.Equal(0, _shutdowns);
    }

    [Fact]
    public void Given_StartupThrows_When_Acquired_Then_PropagatesAndKeepsCountZero()
    {
        var startup = new ReferenceCountedStartup(() => throw new InvalidOperationException("Startup failed."), () => _shutdowns++);

        Assert.Throws<InvalidOperationException>(() => startup.Acquire());

        Assert.Equal(0, startup.Count);
        Assert.Equal(0, _shutdowns);
    }

    [Fact]
    public void Given_FailedStartup_When_AcquiredAgain_Then_TriesStartupAgain()
    {
        var attempts = 0;
        var startup = new ReferenceCountedStartup(
            () =>
            {
                attempts++;
                if (attempts == 1)
                {
                    throw new InvalidOperationException("Startup failed.");
                }
            },
            () => _shutdowns++);
        Assert.Throws<InvalidOperationException>(() => startup.Acquire());

        using var lease = startup.Acquire();

        Assert.Equal(2, attempts);
        Assert.Equal(1, startup.Count);
    }

    [Fact]
    public void Given_FullyReleased_When_AcquiredAgain_Then_RunsStartupAgain()
    {
        var startup = Create();
        startup.Acquire().Dispose();

        using var lease = startup.Acquire();

        Assert.Equal(2, _startups);
        Assert.Equal(1, _shutdowns);
    }
}
