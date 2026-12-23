using System.Text;
using Snip.Miller.Options;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

/// <summary>
/// What mlr 6.24.0 prints for its information flags (<c>--version</c>, <c>--bare-version</c>, <c>-h</c>,
/// <c>--help</c>, <c>-l</c>) and its <c>help</c> and <c>version</c> terminals, measured from the pinned binary. The
/// rest of Miller's help (<c>-L</c>, <c>-f</c>, <c>help topics</c> ...) answers not yet ported, exit 2 (ADR-0168).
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
        ["-l"] = () => string.Concat(MillerVerbCatalogue.MillerVerbNames.Select(name => name + "\n")),
    };

    /// <summary>Answers an information flag.</summary>
    /// <param name="request">The flag.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The exit code.</returns>
    public static int Information(string request, TextWriter output, TextWriter error) =>
        InformationTexts.TryGetValue(request, out Func<string>? text) ? Write(text(), output) : NotYetPorted($"mlr {request}", error);

    /// <summary>Runs a terminal: <c>version</c>, or <c>help</c> with no topic or <c>help verb</c>.</summary>
    /// <param name="arguments">The terminal's name and its arguments.</param>
    /// <param name="portedVerbs">The verbs snip has ported, by name.</param>
    /// <param name="platform">Go's name of the platform, such as <c>windows/amd64</c>.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The exit code.</returns>
    public static int Terminal(IReadOnlyList<string> arguments, IReadOnlyDictionary<string, IMillerVerb> portedVerbs, string platform, TextWriter output, TextWriter error)
    {
        if (arguments[0] == "version")
        {
            return Write($"mlr version {Version} for {platform}/{GoVersion}\n", output);
        }

        if (arguments[0] == "help" && arguments.Count == 1)
        {
            return Write(MillerCommandLine.MainUsage + "\n", output);
        }

        return arguments[0] == "help" && arguments[1] == "verb"
            ? HelpVerbs(arguments, portedVerbs, output, error)
            : NotYetPorted("mlr " + string.Join(' ', arguments), error);
    }

    /// <summary>Writes snip's answer for a part of Miller not yet ported.</summary>
    /// <param name="what">What was asked for.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>Exit code 2.</returns>
    public static int NotYetPorted(string what, TextWriter error)
    {
        error.Write($"snip data: {what} is not yet ported from Miller.\n");
        return 2;
    }

    private static int HelpVerbs(IReadOnlyList<string> arguments, IReadOnlyDictionary<string, IMillerVerb> portedVerbs, TextWriter output, TextWriter error)
    {
        if (arguments.Count == 2)
        {
            return Write("mlr help verb takes at least one required argument.\n", output);
        }

        StringBuilder text = new();
        foreach (string name in arguments.Skip(2))
        {
            if (portedVerbs.TryGetValue(name, out IMillerVerb? verb))
            {
                text.Append(name).Append('\n').Append(verb.Usage);
            }
            else if (MillerVerbCatalogue.MillerVerbNames.Contains(name))
            {
                output.Write(text.ToString());
                return NotYetPorted($"verb {name}", error);
            }
            else
            {
                text.Append($"mlr: verb \"{name}\" not found. Please use \"mlr help list-verbs\" for a list.\n");
            }
        }

        return Write(text.ToString(), output);
    }

    private static int Write(string text, TextWriter output)
    {
        output.Write(text);
        return 0;
    }
}
