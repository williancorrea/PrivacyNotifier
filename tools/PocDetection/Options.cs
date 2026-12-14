using System.Globalization;

namespace PocDetection;

internal sealed record Options(bool Once, TimeSpan PollInterval, string? LogPath, bool ShowHelp, bool ListCapabilities = false)
{
    public const string Usage = """
        Usage: PocDetection [--once | --list-capabilities] [--poll <seconds>] [--log <file>] [--help]

          --once            Read the consent store once, print the active entries and exit.
          --list-capabilities
                            List every capability of the consent store with its latest use and exit.
          --poll <seconds>  Safety poll interval while watching (default: 2).
          --log <file>      Also append every line to <file>.
          --help            Show this help.

        While watching, press Ctrl+C to exit.
        """;

    private static readonly TimeSpan DefaultPollInterval = TimeSpan.FromSeconds(2);

    public static Options Parse(string[] args)
    {
        var once = false;
        var showHelp = false;
        var listCapabilities = false;
        var pollInterval = DefaultPollInterval;
        string? logPath = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--once":
                    once = true;
                    break;
                case "--list-capabilities":
                    listCapabilities = true;
                    break;
                case "--help" or "-h" or "/?":
                    showHelp = true;
                    break;
                case "--poll":
                    pollInterval = ParsePollInterval(NextValue(args, ref i));
                    break;
                case "--log":
                    logPath = NextValue(args, ref i);
                    break;
                default:
                    throw new ArgumentException($"Unknown argument '{args[i]}'.");
            }
        }

        return new Options(once, pollInterval, logPath, showHelp, listCapabilities);
    }

    private static string NextValue(string[] args, ref int index)
    {
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"Missing value for '{args[index]}'.");
        }

        index++;
        return args[index];
    }

    private static TimeSpan ParsePollInterval(string value)
    {
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
            || seconds < 0.1
            || seconds > 60)
        {
            throw new ArgumentException($"Invalid poll interval '{value}': use a number of seconds between 0.1 and 60.");
        }

        return TimeSpan.FromSeconds(seconds);
    }
}
