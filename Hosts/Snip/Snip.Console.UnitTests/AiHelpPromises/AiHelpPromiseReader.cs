using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Console.AiHelpPromises;

/// <summary>
/// Reads the promises out of one section of <c>snip --ai-help</c>, by the form ADR-0386 gives those texts:
/// a code span that starts with <c>snip</c> is a command line, one that starts with a dash (for <c>snip fuzzy</c> also a plus)
/// is one or more options with their values, <c>&lt;name&gt;</c> and words in capitals stand for a value, <c>a|b</c> lists
/// values, and <c>[...]</c> may be left out. A sentence that starts with "Not yet ported" or "Not supported" names what is refused.
/// </summary>
/// <param name="command">The subcommand the section describes, or an empty text for a section about snip itself.</param>
internal sealed partial class AiHelpPromiseReader(string command)
{
    /// <summary>What stands for a value that the help leaves open.</summary>
    public const string AnyValue = "1";

    /// <summary>Reads every promise of the section.</summary>
    /// <param name="section">The section's Markdown.</param>
    /// <returns>The promises, in the order of the text.</returns>
    public IReadOnlyList<AiHelpPromise> Read(string section)
    {
        string[] blocks = [.. Blocks(section)];
        string[] tools = command == "csv" ? [.. blocks.SelectMany(OwnersOf).Distinct()] : [];
        return [.. blocks.SelectMany(block => PromisesOf(block, tools))];
    }

    /// <summary>Reads the parts of the command that the section gives options of their own, such as a csvkit tool.</summary>
    /// <param name="section">The section's Markdown.</param>
    /// <returns>The words after the subcommand, once each.</returns>
    public static IReadOnlyList<string> Owners(string section) => [.. Blocks(section).SelectMany(OwnersOf).Distinct()];

    // A paragraph or a list item, its lines joined and its first one still indented.
    private static IEnumerable<string> Blocks(string section)
    {
        StringBuilder block = new();
        bool isItem = false;
        foreach (string line in section.ReplaceLineEndings("\n").Split('\n').Append(string.Empty))
        {
            bool startsItem = line.TrimStart().StartsWith("- ", StringComparison.Ordinal);
            bool leavesItem = isItem && !line.StartsWith(' ');
            if ((startsItem || leavesItem || line.Length == 0) && block.Length > 0)
            {
                yield return block.ToString();
                block.Clear();
            }

            isItem = startsItem || (isItem && !leavesItem);
            block.Append(block.Length > 0 ? " " : string.Empty).Append(block.Length > 0 ? line.Trim() : line);
        }
    }

    private static IEnumerable<string> OwnersOf(string block)
    {
        Match owners = OwnersPattern().Match(block);
        return owners.Success
            ? owners.Groups["owner"].Captures.Select(capture => capture.Value)
            : [];
    }

    private IEnumerable<AiHelpPromise> PromisesOf(string block, string[] tools)
    {
        string[] owners = [.. OwnersOf(block)];
        bool isUnixOnly = block.Contains("Linux and macOS only", StringComparison.Ordinal);
        foreach (string sentence in SentenceEndPattern().Split(block))
        {
            bool isRefusal = RefusalPattern().IsMatch(sentence);
            foreach (Match span in CodeSpanPattern().Matches(sentence))
            {
                string text = span.Groups["text"].Value;
                foreach (IReadOnlyList<IReadOnlyList<string[]>> attempts in AttemptsFor(text, owners, tools, isRefusal))
                {
                    yield return new AiHelpPromise(text, attempts, isRefusal, isUnixOnly);
                }
            }
        }
    }

    private IEnumerable<IReadOnlyList<IReadOnlyList<string[]>>> AttemptsFor(string span, string[] owners, string[] tools, bool isRefusal)
    {
        foreach (string part in PipePattern().Split(span).Where(part => part.StartsWith("snip ", StringComparison.Ordinal)))
        {
            foreach (string[] commandLine in CommandLines(part["snip ".Length..]))
            {
                yield return [[commandLine]];
            }
        }

        if (!IsOption(span))
        {
            yield break;
        }

        foreach (string[] option in isRefusal ? [Words(WithoutBrackets(span))] : Options(span))
        {
            yield return [.. OwnerChoices(owners, tools).Select(owner => AttemptsWith(owner, option))];
        }
    }

    // Outside a tool's own item an option of snip csv belongs to some of its tools; elsewhere the command itself comes first.
    private static IEnumerable<string[]> OwnerChoices(string[] owners, string[] tools)
    {
        if (tools.Length == 0)
        {
            yield return [];
        }

        foreach (string owner in owners.Length > 0 ? owners : tools)
        {
            yield return [owner];
        }
    }

    // An option is tried alone and with a value, since a refusal can hide behind "a value is required".
    private string[][] AttemptsWith(string[] owner, string[] option)
    {
        string[] prefix = command.Length == 0 ? owner : [command, .. owner];
        string[] alone = [.. prefix, .. option];
        return option.Length == 1 && !option[0].Contains('|', StringComparison.Ordinal)
            ? [alone, [.. alone, AnyValue]]
            : [.. Alternatives(option).Select(words => (string[])[.. prefix, .. words])];
    }

    private static IEnumerable<string[]> CommandLines(string usage)
    {
        string rest = usage;
        while (OptionalPattern().Match(rest) is { Success: true } optional)
        {
            string inner = optional.Groups["inner"].Value;
            rest = rest.Remove(optional.Index, optional.Length);
            if (IsOption(inner))
            {
                yield return Alternatives([.. Words(usage[..usage.IndexOf('[', StringComparison.Ordinal)]), .. Words(inner)]).First();
            }
        }

        foreach (string[] words in Alternatives(Words(rest)))
        {
            yield return words;
        }
    }

    private static IEnumerable<string[]> Options(string span)
    {
        List<string> option = [];
        foreach (string word in Words(WithoutBrackets(span)))
        {
            if (IsOption(word) && option.Count > 0)
            {
                yield return [.. option];
                option.Clear();
            }

            option.Add(word);
        }

        yield return [.. option];
    }

    private static string WithoutBrackets(string span) => span.Replace("[", string.Empty, StringComparison.Ordinal).Replace("]", string.Empty, StringComparison.Ordinal);

    private static bool IsOption(string text) => OptionPattern().IsMatch(text);

    // One command line per value that a|b lists, so that each of them is tried.
    private static IEnumerable<string[]> Alternatives(string[] words)
    {
        int listed = Array.FindIndex(words, word => word.Contains('|', StringComparison.Ordinal) && !word.Contains(' ', StringComparison.Ordinal));
        if (listed < 0)
        {
            return [[.. words.Select(ValueFor)]];
        }

        int valueStart = words[listed].IndexOf('=', StringComparison.Ordinal) + 1;
        string beforeValue = words[listed][..valueStart];
        return words[listed][valueStart..].Trim('<', '>').Split('|')
            .SelectMany(value => Alternatives([.. words[..listed], beforeValue + value, .. words[(listed + 1)..]]));
    }

    private static string ValueFor(string word) => PlaceholderPattern().Replace(word, match => match.Value switch
    {
        "<verb>" => "cat",
        "<tool>" => "csvcut",
        _ => AnyValue,
    });

    private static string[] Words(string commandLine) =>
        [.. WordPattern().Matches(commandLine).Select(word => word.Value.Replace("'", string.Empty, StringComparison.Ordinal).Replace("\"", string.Empty, StringComparison.Ordinal)).Select(word => word.EndsWith("...", StringComparison.Ordinal) ? word[..^3] : word).Where(word => word.Length > 0)];

    [GeneratedRegex(@"^(?:- )?(?:`snip \w+ (?<owner>[a-z]\w*) -|`(?<owner>[a-z]\w+)`(?: and `(?<owner>[a-z]\w+)`)?(?::| run ))")]
    private static partial Regex OwnersPattern();

    [GeneratedRegex(@"`(?<text>[^`]+)`")]
    private static partial Regex CodeSpanPattern();

    [GeneratedRegex(@"(?<=\.) (?=[A-Z])")]
    private static partial Regex SentenceEndPattern();

    [GeneratedRegex(@"^(?:- )?Not (?:yet ported|supported)\b")]
    private static partial Regex RefusalPattern();

    [GeneratedRegex(@" \| ")]
    private static partial Regex PipePattern();

    [GeneratedRegex(@"^(?:--?[A-Za-z0-9?@.]|\+[a-z]$)")]
    private static partial Regex OptionPattern();

    [GeneratedRegex(@" ?\[(?<inner>[^\[\]]*)\](?:\.\.\.)?")]
    private static partial Regex OptionalPattern();

    [GeneratedRegex(@"<[^<>]+>|(?<![A-Za-z])[A-Z]{3,}(?![A-Za-z])")]
    private static partial Regex PlaceholderPattern();

    [GeneratedRegex(@"(?:'[^']*'|""[^""]*""|<[^<>]*>|[^\s'""])+")]
    private static partial Regex WordPattern();
}
