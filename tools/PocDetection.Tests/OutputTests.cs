using PocDetection.Tests.Support;

namespace PocDetection.Tests;

public class OutputTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Given_Info_When_Written_Then_LineHasTimestampAndText(bool useColors)
    {
        var writer = new LineWriter();
        using var output = new Output(writer, useColors, logPath: null);

        output.Info("hello");

        Assert.Matches(@"^\d{2}:\d{2}:\d{2}\.\d{3} hello$", Assert.Single(writer.Lines));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Given_LineWithColor_When_Written_Then_TextIsWritten(bool useColors)
    {
        var writer = new LineWriter();
        using var output = new Output(writer, useColors, logPath: null);

        output.Line("colored", ConsoleColor.Green);

        Assert.EndsWith(" colored", Assert.Single(writer.Lines));
    }

    [Fact]
    public void Given_SameWarningTwice_When_Warn_Then_WritesItOnce()
    {
        var writer = new LineWriter();
        using var output = new Output(writer, useColors: false, logPath: null);

        output.Warn("access denied");
        output.Warn("access denied");
        output.Warn("other");

        Assert.Equal(1, writer.Count("WARN access denied"));
        Assert.Equal(1, writer.Count("WARN other"));
    }

    [Fact]
    public void Given_LogPath_When_LinesWritten_Then_TheyAreAppendedToTheFile()
    {
        var logPath = Path.Combine(Path.GetTempPath(), $"pocdetection-{Guid.NewGuid():N}.log");
        try
        {
            using (var output = new Output(new LineWriter(), useColors: false, logPath))
            {
                output.Info("first");
                output.Warn("second");
            }

            var lines = File.ReadAllLines(logPath);
            Assert.Equal(2, lines.Length);
            Assert.EndsWith(" first", lines[0]);
            Assert.EndsWith(" WARN second", lines[1]);
        }
        finally
        {
            File.Delete(logPath);
        }
    }
}
