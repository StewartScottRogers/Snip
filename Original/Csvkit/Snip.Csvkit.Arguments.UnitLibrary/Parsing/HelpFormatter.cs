using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>
/// CPython 3.14's <c>argparse.HelpFormatter</c> (Lib/argparse.py lines 161-710) for a parser
/// with no argument groups beyond its own two, no mutually exclusive groups and no custom usage.
/// </summary>
internal sealed class HelpFormatter
{
    private static readonly Regex LongBreak = new("\n\n\n+", RegexOptions.CultureInvariant);
    private static readonly Regex AsciiWhitespace = new("[ \t\n\r\f\v]+", RegexOptions.CultureInvariant);

    private const int IndentIncrement = 2;
    private const string UsagePrefix = "usage: ";

    private readonly string prog;
    private readonly int width;
    private readonly int maxHelpPosition;
    private readonly HelpTheme theme;

    internal HelpFormatter(string prog, ArgumentParserConsole console)
    {
        this.prog = prog;
        width = ColumnsOf(console) - 2;
        maxHelpPosition = Math.Min(24, Math.Max(width - 20, IndentIncrement * 2));
        theme = HelpTheme.For(console);
    }

    /// <summary><c>parser.format_usage()</c>.</summary>
    internal string FormatUsage(IReadOnlyList<ParserAction> actions) => Finish(FormatUsageItem(actions));

    /// <summary><c>parser.format_help()</c>.</summary>
    internal string FormatHelp(IReadOnlyList<ParserAction> actions, string? description, string? epilog)
    {
        int actionMaxLength = actions.Max(action => theme.Decolor(Invocation(action)).Length + IndentIncrement);
        StringBuilder help = new(FormatUsageItem(actions));
        help.Append(FormatText(description));
        help.Append(FormatSection("positional arguments", actions.Where(action => action.IsPositional), actionMaxLength));
        help.Append(FormatSection("options", actions.Where(action => !action.IsPositional), actionMaxLength));
        help.Append(FormatText(epilog));
        return Finish(help.ToString());
    }

    /// <summary>The help a <c>version</c> action prints: its text, filled.</summary>
    internal string FormatVersion(string version) => Finish(FormatText(version));

    // shutil.get_terminal_size().columns: COLUMNS when a positive int, else the terminal's, else 80.
    private static int ColumnsOf(ArgumentParserConsole console)
    {
        string? text = console.ReadEnvironmentVariable("COLUMNS");
        if (text is not null && PythonText.TryParseInt(text, out BigInteger columns) && columns > 0)
        {
            return (int)BigInteger.Min(columns, 1_000_000);
        }

        return console.TerminalColumns > 0 ? console.TerminalColumns : 80;
    }

    private static string Finish(string help) => LongBreak.Replace(help, "\n\n").Trim('\n') + "\n";

    private static string Collapse(string text) => PythonText.Strip(AsciiWhitespace.Replace(text, " "));

    private string FormatText(string? text)
    {
        if (text is null)
        {
            return string.Empty;
        }

        if (text.Contains("%(prog)", StringComparison.Ordinal))
        {
            text = PythonText.PercentFormat(text, key => key == "prog" ? prog : throw new KeyNotFoundException(key));
        }

        return string.Join('\n', TextWrapper.Wrap(Collapse(text), Math.Max(width, 11))) + "\n\n";
    }

    private string FormatSection(string heading, IEnumerable<ParserAction> actions, int actionMaxLength)
    {
        string items = string.Concat(actions.Select(action => FormatAction(action, actionMaxLength)));
        return items.Length == 0 ? string.Empty : $"\n{theme.Heading}{heading}:{theme.Reset}\n{items}\n";
    }

    private string FormatUsageItem(IReadOnlyList<ParserAction> actions)
    {
        List<string> optionalParts = [.. actions.Where(action => !action.IsPositional).Select(OptionUsagePart)];
        List<string> positionalParts = [.. actions.Where(action => action.IsPositional).Select(PositionalUsagePart)];
        string usage = string.Join(' ', [prog, .. optionalParts, .. positionalParts]);
        if (UsagePrefix.Length + theme.Decolor(usage).Length > width)
        {
            usage = string.Join('\n', WrapUsage(optionalParts, positionalParts));
        }

        return $"{theme.Usage}{UsagePrefix}{theme.Reset}{theme.Prog}{prog}{theme.Reset}{usage[prog.Length..]}\n\n";
    }

    private List<string> WrapUsage(List<string> optionalParts, List<string> positionalParts)
    {
        if (UsagePrefix.Length + prog.Length <= 0.75 * width)
        {
            string indent = new(' ', UsagePrefix.Length + prog.Length + 1);
            List<string> lines = UsageLines([prog, .. optionalParts], indent, UsagePrefix.Length - 1);
            lines[0] = lines[0][indent.Length..];
            lines.AddRange(UsageLines(positionalParts, indent, indent.Length - 1));
            return lines;
        }

        string prefixIndent = new(' ', UsagePrefix.Length);
        int start = prefixIndent.Length - 1;
        List<string> allLines = UsageLines([.. optionalParts, .. positionalParts], prefixIndent, start);
        if (allLines.Count > 1)
        {
            allLines = UsageLines(optionalParts, prefixIndent, start);
            allLines.AddRange(UsageLines(positionalParts, prefixIndent, start));
        }

        return [prog, .. allLines];
    }

    // The get_lines helper inside HelpFormatter._format_usage.
    private List<string> UsageLines(List<string> parts, string indent, int lineLength)
    {
        List<string> lines = [];
        List<string> line = [];
        foreach (string part in parts)
        {
            int partLength = theme.Decolor(part).Length;
            if (lineLength + 1 + partLength > width && line.Count > 0)
            {
                lines.Add(indent + string.Join(' ', line));
                line.Clear();
                lineLength = indent.Length - 1;
            }

            line.Add(part);
            lineLength += partLength + 1;
        }

        if (line.Count > 0)
        {
            lines.Add(indent + string.Join(' ', line));
        }

        return lines;
    }

    private string OptionUsagePart(ParserAction action)
    {
        string option = action.OptionStrings[0];
        string colour = option.Length > 2 ? theme.SummaryLongOption : theme.SummaryShortOption;
        string part = action.TakesNoStrings
            ? $"{colour}{option}{theme.Reset}"
            : $"{colour}{option} {theme.SummaryLabel}{FormatArguments(action, action.Dest!.ToUpperInvariant())}{theme.Reset}";
        return $"[{part}]";
    }

    private string PositionalUsagePart(ParserAction action) =>
        theme.SummaryAction + FormatArguments(action, action.Dest!) + theme.Reset;

    private string FormatAction(ParserAction action, int actionMaxLength)
    {
        int helpPosition = Math.Min(actionMaxLength + 2, maxHelpPosition);
        int helpWidth = Math.Max(width - helpPosition, 11);
        int actionWidth = helpPosition - IndentIncrement - 2;
        string header = Invocation(action);
        string plainHeader = theme.Decolor(header);
        string indent = new(' ', IndentIncrement);
        int indentFirst = helpPosition;
        StringBuilder parts = new(indent);
        if (string.IsNullOrEmpty(action.Help) || plainHeader.Length > actionWidth)
        {
            parts.Append(header).Append('\n');
        }
        else
        {
            parts.Append(plainHeader.PadRight(actionWidth).Replace(plainHeader, header, StringComparison.Ordinal)).Append("  ");
            indentFirst = 0;
        }

        AppendHelpLines(parts, action, helpWidth, indentFirst, helpPosition);
        return parts.ToString();
    }

    private void AppendHelpLines(StringBuilder parts, ParserAction action, int helpWidth, int indentFirst, int helpPosition)
    {
        if (action.Help is null || PythonText.Strip(action.Help).Length == 0)
        {
            if (parts[^1] != '\n')
            {
                parts.Append('\n');
            }

            return;
        }

        List<string> lines = TextWrapper.Wrap(Collapse(ExpandHelp(action)), helpWidth);
        for (int index = 0; index < lines.Count; index++)
        {
            parts.Append(' ', index == 0 ? indentFirst : helpPosition).Append(lines[index]).Append('\n');
        }
    }

    // HelpFormatter._expand_help.
    private string ExpandHelp(ParserAction action)
    {
        string help = action.Help!;
        if (!help.Contains('%'))
        {
            return help;
        }

        Dictionary<string, string> parameters = new()
        {
            ["prog"] = prog,
            ["dest"] = PythonText.Str(action.Dest),
            ["default"] = PythonText.Str(action.Default),
            ["metavar"] = PythonText.Str(action.Metavar),
            ["type"] = PythonText.Str(action.Type?.Name),
            ["choices"] = ChoicesParameter(action),
        };
        return PythonText.PercentFormat(help, key => parameters[key]);
    }

    private static string ChoicesParameter(ParserAction action) =>
        action.Choices is null ? "None" : PythonText.JoinStr(", ", action.Choices);

    // HelpFormatter._format_action_invocation.
    private string Invocation(ParserAction action)
    {
        if (action.IsPositional)
        {
            return theme.Action + Metavar(action, action.Dest!) + theme.Reset;
        }

        string options = string.Join(", ", action.OptionStrings.Select(option =>
            (option.Length > 2 ? theme.LongOption : theme.ShortOption) + option + theme.Reset));
        return action.TakesNoStrings
            ? options
            : $"{options} {theme.Label}{FormatArguments(action, action.Dest!.ToUpperInvariant())}{theme.Reset}";
    }

    private static string Metavar(ParserAction action, string defaultMetavar) =>
        action.Metavar
        ?? (action.Choices is null ? defaultMetavar : "{" + PythonText.JoinStr(",", action.Choices) + "}");

    // HelpFormatter._format_args.
    private static string FormatArguments(ParserAction action, string defaultMetavar)
    {
        string metavar = Metavar(action, defaultMetavar);
        return action.Nargs.Kind switch
        {
            ArgumentNargsKind.Single => metavar,
            ArgumentNargsKind.Optional => $"[{metavar}]",
            ArgumentNargsKind.ZeroOrMore => $"[{metavar} ...]",
            ArgumentNargsKind.OneOrMore => $"{metavar} [{metavar} ...]",
            _ => string.Join(' ', Enumerable.Repeat(metavar, action.Nargs.Count)),
        };
    }

}
