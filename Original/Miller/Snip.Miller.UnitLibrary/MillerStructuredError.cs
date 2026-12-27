using System.Globalization;
using System.Text;
using Snip.Miller.Options;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

/// <summary>
/// A command-line error as <c>--errors-json</c> has mlr 6.24.0 write it (<c>pkg/climain/errors_json.go</c>): a JSON object on
/// standard error in place of the message's line. Each method takes what standard error would get without the flag and gives
/// what it gets with it: what mlr writes there before it returns the error (a verb's usage, <c>cannot parse DSL
/// expression</c>) stays as text.
/// </summary>
internal static class MillerStructuredError
{
    private const string Prefix = "mlr: ";

    private const string ParsePreamble = "mlr: cannot parse DSL expression.\n";

    /// <summary>The characters Go writes as a backslash and one character.</summary>
    private static readonly Dictionary<char, string> ShortEscapes = new()
    {
        ['"'] = "\\\"",
        ['\\'] = @"\\",
        ['\b'] = @"\b",
        ['\f'] = @"\f",
        ['\n'] = @"\n",
        ['\r'] = @"\r",
        ['\t'] = @"\t",
    };

    /// <summary>The characters beyond the control characters that Go writes by their code.</summary>
    private const string CodePointEscaped = "<>&\u2028\u2029";

    /// <summary>The start of each message that mlr's error itself starts with <c>mlr: </c>; every other such prefix is added as it is printed.</summary>
    private static readonly string[] ErrorsNamingMlr =
    [
        "mlr: option ",
        "mlr: 'then' ",
        "mlr: verb ",
        "mlr: -I option ",
        "mlr: \"",
        "mlr: unrecognized I/O format ",
        "mlr: --nr-progress-mod ",
        "mlr: --records-per-batch ",
        "mlr: --seed ",
        "mlr: --key-color ",
        "mlr: --value-color ",
        "mlr: --pass-color ",
        "mlr: --fail-color ",
        "mlr: --help-color ",
    ];

    /// <summary>
    /// Part of each message that mlr returns from building a verb, after the command line is read, so that its kind is decided by
    /// the message, even where snip's verb finds the fault as it reads its arguments.
    /// </summary>
    private static readonly string[] ErrorsOfBuilding =
    [
        ": accumulator \"",
        ": -a and -f are both required ",
        ": If -d and -o ",
        " as floating-point EWMA coefficient",
        ": cannot compile regex ",
        "mlr label: labels must be unique",
        " value should be number",
        "mlr seqgen: step must not be zero",
    ];

    /// <summary>Tells whether errors are asked for as JSON: <c>--errors-json</c> anywhere among the arguments, or a truthy <c>MLR_ERRORS_JSON</c>.</summary>
    /// <param name="arguments">The whole command line after the program's name.</param>
    /// <param name="readVariable">Reads an environment variable.</param>
    /// <returns>Whether they are.</returns>
    public static bool IsAskedFor(IReadOnlyList<string> arguments, Func<string, string?> readVariable) =>
        arguments.Contains("--errors-json", StringComparer.Ordinal) || CommandRefusingProcesses.IsAskedForBy(readVariable("MLR_ERRORS_JSON"));

    /// <summary>Gives the report of a command line that does not parse.</summary>
    /// <param name="commandLine">The command line, whose outcome is an error.</param>
    /// <returns>What standard error gets.</returns>
    public static string OfCommandLine(MillerCommandLine commandLine)
    {
        if (commandLine.UnknownFlag is string flag)
        {
            return Object(commandLine.ErrorMessage, "unknown-flag", flag, null, "Run 'mlr --help' for a list of main flags.", MainFlagNames());
        }

        return commandLine.UnknownVerb is string verb
            ? Object(commandLine.ErrorMessage, "unknown-verb", verb, null, "Run 'mlr -l' for a list of verbs, or 'mlr help verb <name>' for details.", MillerVerbCatalogue.MillerVerbNames)
            : Categorized(WithoutAddedPrefix(commandLine.ErrorMessage));
    }

    /// <summary>Gives the report of a verb that refused its arguments while the command line was read: a <c>verb-option-error</c>, unless mlr finds that fault later.</summary>
    /// <param name="verb">The verb's name.</param>
    /// <param name="standardError">What the verb wrote on standard error, ending in a newline.</param>
    /// <returns>What standard error gets; unchanged when the verb wrote its usage and no message.</returns>
    public static string OfVerbArguments(string verb, string standardError)
    {
        string text = standardError[..^1];
        int messageStart = text.StartsWith("Usage: ", StringComparison.Ordinal) ? text.LastIndexOf('\n') + 1 : 0;
        string message = text[messageStart..];
        if (!message.StartsWith("mlr", StringComparison.Ordinal))
        {
            return standardError;
        }

        bool isFoundBuilding = Array.Exists(ErrorsOfBuilding, part => message.Contains(part, StringComparison.Ordinal));
        return text[..messageStart] + (isFoundBuilding ? Categorized(message) : VerbOptionError(message, verb, QuotedToken(message)));
    }

    /// <summary>Gives the report of any other error that ends the run before records are read, whose kind its message decides.</summary>
    /// <param name="standardError">What standard error gets without the flag, ending in a newline.</param>
    /// <returns>What it gets with it.</returns>
    public static string OfRunError(string standardError)
    {
        string preamble = standardError.StartsWith(ParsePreamble, StringComparison.Ordinal) ? ParsePreamble : string.Empty;
        return preamble + Categorized(WithoutAddedPrefix(standardError[preamble.Length..^1]));
    }

    /// <summary>Gives the message as mlr's error has it: without the <c>mlr: </c> that mlr adds only as it prints.</summary>
    private static string WithoutAddedPrefix(string message) =>
        message.StartsWith(Prefix, StringComparison.Ordinal) && !NamesMlr(message) ? message[Prefix.Length..] : message;

    private static string Categorized(string message)
    {
        bool isAboutTheDsl = message.Contains("DSL expression", StringComparison.Ordinal) || message.Contains("parse error:", StringComparison.Ordinal);
        return isAboutTheDsl
            ? Object(message, "dsl-parse-error", string.Empty, null, "Run 'mlr put --help' for DSL syntax reference.", [])
            : Object(message, "generic", string.Empty, null, null, []);
    }

    private static string VerbOptionError(string message, string verb, string token)
    {
        IReadOnlyList<string> flags = MillerVerbOptionNames.Of(verb);
        return Object(message, "verb-option-error", token, verb, $"Run 'mlr {verb} --help' for a list of options.", flags.Count > 0 ? flags : MainFlagNames());
    }

    private static bool NamesMlr(string message) =>
        Array.Exists(ErrorsNamingMlr, start => message.StartsWith(start, StringComparison.Ordinal))
        || message.Contains(" was specified along with --norc", StringComparison.Ordinal);

    /// <summary>Gives what stands between the first two double quotes, or nothing.</summary>
    private static string QuotedToken(string message)
    {
        string[] parts = message.Split('"', 3);
        return parts.Length == 3 ? parts[1] : string.Empty;
    }

    private static IReadOnlyList<string> MainFlagNames() =>
        [.. MillerMainFlagNames.All.SelectMany(flag => flag.AltNames.Prepend(flag.Name)).Distinct(StringComparer.Ordinal)];

    /// <summary>Writes the object as Go's <c>MarshalIndent</c> does, leaving out the empty members.</summary>
    private static string Object(string error, string kind, string token, string? verb, string? hint, IReadOnlyList<string> candidates)
    {
        StringBuilder json = new("{\n  \"error\": ");
        AppendString(json, error);
        AppendMember(json, "kind", kind);
        AppendMember(json, "token", token);
        AppendMember(json, "verb", verb);
        AppendMember(json, "hint", hint);
        AppendNearMatches(json, token, candidates);
        return json.Append("\n}\n").ToString();
    }

    private static void AppendMember(StringBuilder json, string name, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            json.Append(",\n  \"").Append(name).Append("\": ");
            AppendString(json, value);
        }
    }

    private static void AppendNearMatches(StringBuilder json, string token, IReadOnlyList<string> candidates)
    {
        IReadOnlyList<string> matches = token.Length == 0 ? [] : NearMatches(token, candidates);
        if (matches.Count == 0)
        {
            return;
        }

        string separator = ",\n  \"did_you_mean\": [\n    ";
        foreach (string match in matches)
        {
            json.Append(separator);
            AppendString(json, match);
            separator = ",\n    ";
        }

        json.Append("\n  ]");
    }

    /// <summary>
    /// Gives at most three candidates near the token, the nearest first and then by name: within an edit distance of 1 for a
    /// token of up to 3 bytes, 2 up to 6 and 3 beyond, without regard to case.
    /// </summary>
    private static IReadOnlyList<string> NearMatches(string token, IReadOnlyList<string> candidates)
    {
        string query = token.ToLowerInvariant();
        int length = Encoding.UTF8.GetByteCount(query);
        int maximum = length <= 3 ? 1 : length <= 6 ? 2 : 3;
        Rune[] queryRunes = [.. query.EnumerateRunes()];
        return [.. candidates
            .Select(name => (Name: name, Distance: Distance(queryRunes, [.. name.ToLowerInvariant().EnumerateRunes()], maximum)))
            .Where(scored => scored.Distance <= maximum)
            .OrderBy(scored => scored.Distance)
            .ThenBy(scored => scored.Name, StringComparer.Ordinal)
            .Take(3)
            .Select(scored => scored.Name)];
    }

    /// <summary>
    /// The edit distance, or more than <paramref name="maximum"/> without working it out when the lengths alone differ by
    /// more, so that a very long argument costs nothing.
    /// </summary>
    private static int Distance(Rune[] first, Rune[] second, int maximum)
    {
        if (Math.Abs(first.Length - second.Length) > maximum)
        {
            return maximum + 1;
        }

        int[] row = [.. Enumerable.Range(0, second.Length + 1)];
        for (int i = 1; i <= first.Length; i++)
        {
            int diagonal = row[0];
            row[0] = i;
            for (int j = 1; j <= second.Length; j++)
            {
                int substituted = diagonal + (first[i - 1] == second[j - 1] ? 0 : 1);
                diagonal = row[j];
                row[j] = Math.Min(substituted, Math.Min(row[j - 1], diagonal) + 1);
            }
        }

        return row[second.Length];
    }

    /// <summary>Writes a JSON string as Go does: <c>&lt;</c>, <c>&gt;</c>, <c>&amp;</c> and the two line separators escaped, other text as it is.</summary>
    private static void AppendString(StringBuilder json, string value)
    {
        json.Append('"');
        foreach (char character in value)
        {
            AppendCharacter(json, character);
        }

        json.Append('"');
    }

    private static void AppendCharacter(StringBuilder json, char character)
    {
        if (ShortEscapes.TryGetValue(character, out string? escape))
        {
            json.Append(escape);
        }
        else if (character < ' ' || CodePointEscaped.Contains(character, StringComparison.Ordinal))
        {
            json.Append(@"\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
        }
        else
        {
            json.Append(character);
        }
    }
}
