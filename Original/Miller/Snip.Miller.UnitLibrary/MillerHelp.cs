using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Help;
using Snip.Miller.Options;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

/// <summary>
/// What mlr 6.24.0 prints for its information flags (<c>--version</c>, <c>-h</c>, <c>-l</c>, <c>-f</c>,
/// <c>--list-color-names</c> ...) and its <c>help</c> and <c>version</c> terminals, measured from the pinned binary.
/// Miller's search for a name and <c>--as-json</c> answer not yet ported, exit 2 (ADR-0168, ADR-0269).
/// </summary>
internal static class MillerHelp
{
    /// <summary>Miller's version.</summary>
    public const string Version = "6.24.0";

    /// <summary>The Go release the pinned mlr 6.24.0 was built with, which <c>mlr version</c> names.</summary>
    public const string GoVersion = "go1.26.10";

    private static readonly Dictionary<string, Func<string>> InformationTexts = new(StringComparer.Ordinal)
    {
        ["--version"] = () => $"mlr {Version}\n",
        ["--bare-version"] = () => Version + "\n",
        ["-h"] = () => MillerCommandLine.MainUsage + "\n",
        ["--help"] = () => MillerCommandLine.MainUsage + "\n",
        ["--list-color-codes"] = MillerColorHelp.ColorCodes,
        ["--list-color-names"] = MillerColorHelp.ColorNames,
    };

    /// <summary>The help topics a flag stands for.</summary>
    private static readonly Dictionary<string, string> TopicsByShorthand = new(StringComparer.Ordinal)
    {
        ["-g"] = "flags",
        ["-l"] = "list-verbs",
        ["-L"] = "usage-verbs",
        ["-f"] = "list-functions",
        ["-F"] = "usage-functions",
        ["-k"] = "list-keywords",
        ["-K"] = "usage-keywords",
    };

    /// <summary>Answers an information flag.</summary>
    /// <param name="request">The flag.</param>
    /// <param name="portedVerbs">The verbs snip has ported, by name.</param>
    /// <param name="heading">Gives the name that heads a part of the text as it is written, with its colour if it has one.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The exit code.</returns>
    public static int Information(string request, IReadOnlyDictionary<string, IMillerVerb> portedVerbs, Func<string, string> heading, TextWriter output, TextWriter error)
    {
        if (TopicsByShorthand.TryGetValue(request, out string? topic))
        {
            return Topics(portedVerbs, heading, output, error).Answer(topic, []);
        }

        return Write(InformationTexts[request](), output);
    }

    /// <summary>Runs a terminal: <c>version</c>, or <c>help</c> with no topic or a ported one.</summary>
    /// <param name="arguments">The terminal's name and its arguments.</param>
    /// <param name="portedVerbs">The verbs snip has ported, by name.</param>
    /// <param name="heading">Gives the name that heads a part of the text as it is written, with its colour if it has one.</param>
    /// <param name="platform">Go's name of the platform, such as <c>windows/amd64</c>.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The exit code.</returns>
    public static int Terminal(IReadOnlyList<string> arguments, IReadOnlyDictionary<string, IMillerVerb> portedVerbs, Func<string, string> heading, string platform, TextWriter output, TextWriter error) => arguments[0] switch
    {
        "version" => Write($"mlr version {Version} for {platform}/{GoVersion}\n", output),
        "help" when arguments.Count == 1 => Write(MillerCommandLine.MainUsage + "\n", output),

        // Miller takes --as-json anywhere after help.
        "help" when !arguments.Contains("--as-json") => Topics(portedVerbs, heading, output, error).Answer(arguments[1], [.. arguments.Skip(2)]),
        _ => NotYetPorted("mlr " + string.Join(' ', arguments), error),
    };

    /// <summary>Writes snip's answer for a part of Miller not yet ported.</summary>
    /// <param name="what">What was asked for.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>Exit code 2.</returns>
    public static int NotYetPorted(string what, TextWriter error)
    {
        error.Write($"snip data: {what} is not yet ported from Miller.\n");
        return 2;
    }

    private static MillerHelpTopics Topics(IReadOnlyDictionary<string, IMillerVerb> portedVerbs, Func<string, string> heading, TextWriter output, TextWriter error) =>
        new(portedVerbs, RecordReaderCatalogue.NotYetPortedFormatNames, IsUnportedFlag, heading, output, error);

    private static bool IsUnportedFlag(string flag) =>
        MillerUnportedOptions.IsUnportedFlag(flag, RecordReaderCatalogue.NotYetPortedFormatNames, RecordWriterCatalogue.NotYetPortedFormatNames);

    private static int Write(string text, TextWriter output)
    {
        output.Write(text);
        return 0;
    }
}
