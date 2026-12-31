using System.Text.RegularExpressions;

namespace Snip.Console.AiHelpPromises;

/// <summary>
/// Finds in a command's standard error that it refused an option, a listed value or a subcommand, as unknown or as not ported:
/// in the words of each upstream's own parser. Any other error, such as a file that does not exist, is not a refusal.
/// </summary>
internal static partial class AiHelpRefusal
{
    /// <summary>Finds the refusal of something the help names.</summary>
    /// <param name="arguments">The command line after <c>snip</c>.</param>
    /// <param name="error">What the run wrote to standard error.</param>
    /// <returns>The refusing words, or <see langword="null"/> when there are none.</returns>
    public static string? Find(IReadOnlyList<string> arguments, string error)
    {
        Match? unknown = UnknownPattern().Matches(error).FirstOrDefault(match => match.Groups["what"].Value != AiHelpPromiseReader.AnyValue);
        return unknown?.Value ?? NotSupportedPattern().Matches(error).Select(line => line.Value).FirstOrDefault(line => Names(line, arguments));
    }

    // A listing that ends at a part not yet ported, as snip data -g does, names that part and not what was asked for.
    private static bool Names(string line, IReadOnlyList<string> arguments) =>
        line.StartsWith($"snip {arguments[0]}: not yet ported", StringComparison.Ordinal)
        || arguments.Skip(1).Any(argument => argument != AiHelpPromiseReader.AnyValue && line[(line.IndexOf(arguments[0], StringComparison.Ordinal) + arguments[0].Length)..].Contains(argument, StringComparison.Ordinal));

    [GeneratedRegex("""
        unexpected\ argument\ '(?<what>[^']*)'
        | unrecognized\ (?:arguments:|flag)\ (?<what>\S+)
        | [Uu]nknown\ (?:option:?|flag:)\ (?<what>\S+)
        | unknown\ shorthand\ flag:\ '(?<what>[^']*)'
        | invalid\ option\ --\ '(?<what>[^']*)'
        | unrecognized\ option\ '(?<what>[^']*)'
        | option\ (?:"(?<what>[^"]*)"\ )?not\ recognized
        | unknown\ command\ ["'](?<what>[^"']*)["']
        | (?:verb|format)\ "(?<what>[^"]*)"\ not\ found
        | unrecognized\ (?:input|I/O)\ format\ "(?<what>[^"]*)"
        | invalid\ (?:value|choice:)\ '(?<what>[^']*)'
        | choice\ '(?<what>[^']*)'\ is\ unrecognized
        | unknown\ --ai-help\ category\ '(?<what>[^']*)'
        """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex UnknownPattern();

    [GeneratedRegex("^snip .*(?:not yet ported|not supported, by design|does not support).*$", RegexOptions.Multiline)]
    private static partial Regex NotSupportedPattern();
}
