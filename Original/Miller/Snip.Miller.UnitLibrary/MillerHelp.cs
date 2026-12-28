using Snip.Miller.Help;
using Snip.Miller.Options;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

/// <summary>
/// What mlr 6.24.0 prints for its information flags (<c>--version</c>, <c>-h</c>, <c>-l</c>, <c>-f</c>,
/// <c>--list-color-names</c> ...) and its <c>help</c> and <c>version</c> terminals, measured from the pinned binary.
/// With <c>--as-json</c> or <c>MLR_HELP_JSON</c>, <c>help</c> prints JSON instead (<see cref="MillerJsonHelp"/>, ADR-0551).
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
    /// <param name="portedVerbs">The verbs, by name.</param>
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

    /// <summary>Runs a terminal: <c>version</c>, or <c>help</c>.</summary>
    /// <param name="arguments">The terminal's name and its arguments.</param>
    /// <param name="portedVerbs">The verbs, by name.</param>
    /// <param name="heading">Gives the name that heads a part of the text as it is written, with its colour if it has one.</param>
    /// <param name="platform">Go's name of the platform, such as <c>windows/amd64</c>.</param>
    /// <param name="helpJsonSetting">The value of <c>MLR_HELP_JSON</c>, or <see langword="null"/> when it is not set.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The exit code.</returns>
    public static int Terminal(IReadOnlyList<string> arguments, IReadOnlyDictionary<string, IMillerVerb> portedVerbs, Func<string, string> heading, string platform, string? helpJsonSetting, TextWriter output, TextWriter error) => arguments[0] switch
    {
        "version" => Write($"mlr version {Version} for {platform}/{GoVersion}\n", output),

        // Miller takes --as-json anywhere after help.
        "help" when arguments.Contains("--as-json") || MillerJsonHelp.IsAskedForBy(helpJsonSetting) => Json(arguments, output),
        "help" when arguments.Count == 1 => Write(MillerCommandLine.MainUsage + "\n", output),
        "help" => Topics(portedVerbs, heading, output, error).Answer(arguments[1], [.. arguments.Skip(2)]),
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

    private static int Json(IReadOnlyList<string> arguments, TextWriter output)
    {
        (string text, int exitCode) = MillerJsonHelp.Answer([.. arguments.Skip(1).Where(argument => argument != "--as-json")]);
        output.Write(text);
        return exitCode;
    }

    private static MillerHelpTopics Topics(IReadOnlyDictionary<string, IMillerVerb> portedVerbs, Func<string, string> heading, TextWriter output, TextWriter error) =>
        new(portedVerbs, MillerUnportedOptions.IsUnportedFlag, heading, output, error);

    private static int Write(string text, TextWriter output)
    {
        output.Write(text);
        return 0;
    }
}
