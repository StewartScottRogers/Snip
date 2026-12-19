using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>
/// One run of CPython 3.14's <c>ArgumentParser._parse_known_args</c> (Lib/argparse.py lines
/// 2058-2363) and <c>parse_args</c>'s check for unrecognised arguments.
/// </summary>
internal sealed class ParseRun
{
    // ArgumentParser._get_nargs_pattern, indexed by ArgumentNargsKind; {0} is an integer nargs.
    private static readonly string[] OptionPatterns = ["([A])", "(A?)", "(A*)", "(A+)", "([AO]{{{0}}})"];
    private static readonly string[] PositionalPatterns = ["(-*A-*)", "(-*A?-*)", "(-*[A-]*)", "(-*A[A-]*)", "((?:-*A){{{0}}}-*)"];

    private readonly ArgumentParser parser;
    private readonly List<string> arguments;
    private readonly string pattern;
    private readonly Dictionary<int, List<OptionMatch>> optionMatches = [];
    private readonly Dictionary<string, object?> values = [];
    private readonly HashSet<ParserAction> seen = [];
    private readonly List<string> extras = [];
    private readonly List<ParserAction> positionals;

    internal ParseRun(ArgumentParser parser, IReadOnlyList<string> arguments)
    {
        this.parser = parser;
        this.arguments = [.. arguments];
        pattern = ClassifyArguments();
        positionals = [.. parser.Actions.Where(action => action.IsPositional)];
        foreach (ParserAction action in parser.Actions.Where(action => action.Dest is not null))
        {
            values.TryAdd(action.Dest!, action.Default);
        }
    }

    internal ArgumentValues Run()
    {
        int start = 0;
        int lastOption = optionMatches.Count > 0 ? optionMatches.Keys.Max() : -1;
        while (start <= lastOption)
        {
            start = ConsumeUpToNextOption(start);
        }

        extras.AddRange(arguments[ConsumePositionals(start)..]);
        ApplyUnseenDefaults();
        if (extras.Count > 0)
        {
            throw new ArgumentError(null, "unrecognized arguments: " + string.Join(' ', extras));
        }

        return new ArgumentValues(values);
    }

    private static string NargsPattern(ParserAction action)
    {
        string[] patterns = action.IsPositional ? PositionalPatterns : OptionPatterns;
        return string.Format(CultureInfo.InvariantCulture, patterns[(int)action.Nargs.Kind], action.Nargs.Count);
    }

    private string ClassifyArguments()
    {
        char[] classes = new char[arguments.Count];
        int index = 0;
        for (; index < arguments.Count && arguments[index] != "--"; index++)
        {
            List<OptionMatch>? matches = parser.MatchOption(arguments[index]);
            classes[index] = matches is null ? 'A' : 'O';
            if (matches is not null)
            {
                optionMatches[index] = matches;
            }
        }

        if (index < arguments.Count)
        {
            classes[index] = '-';
            Array.Fill(classes, 'A', index + 1, arguments.Count - index - 1);
        }

        return new string(classes);
    }

    // One pass of _parse_known_args's loop: operands up to the next option, then the option.
    private int ConsumeUpToNextOption(int start)
    {
        int nextOption = start;
        while (!optionMatches.ContainsKey(nextOption))
        {
            nextOption++;
        }

        int positionalsEnd = nextOption == start ? start : ConsumePositionals(start);
        if (positionalsEnd > start)
        {
            return positionalsEnd;
        }

        extras.AddRange(arguments[start..nextOption]);
        return ConsumeOptional(nextOption);
    }

    private int ConsumeOptional(int start)
    {
        OptionMatch first = OnlyMatchAt(start);
        if (first.Action is null)
        {
            extras.Add(arguments[start]);
            return start + 1;
        }

        List<(ParserAction Action, List<string> Strings)> taken = [];
        OptionMatch? last = TakeExplicitArguments(first, taken);
        int stop = start + 1;
        if (last is not null)
        {
            int count = MatchArgument(last.Action!, pattern[stop..]);
            taken.Add((last.Action!, arguments.GetRange(stop, count)));
            stop += count;
        }

        foreach ((ParserAction action, List<string> strings) in taken)
        {
            TakeAction(action, strings);
        }

        return stop;
    }

    private OptionMatch OnlyMatchAt(int start)
    {
        List<OptionMatch> matches = optionMatches[start];
        if (matches.Count > 1)
        {
            string options = string.Join(", ", matches.Select(match => match.OptionString));
            throw new ArgumentError(null, $"ambiguous option: {arguments[start]} could match {options}");
        }

        return matches[0];
    }

    private OptionMatch? TakeExplicitArguments(OptionMatch first, List<(ParserAction Action, List<string> Strings)> taken)
    {
        OptionMatch? current = first;
        while (current?.ExplicitArgument is not null)
        {
            current = SplitExplicitArgument(current, taken);
        }

        return current;
    }

    // The explicit-argument branch of consume_optional: "--opt=value", "-ovalue" and "-xyz".
    private OptionMatch? SplitExplicitArgument(OptionMatch current, List<(ParserAction Action, List<string> Strings)> taken)
    {
        ParserAction action = current.Action!;
        string explicitArgument = current.ExplicitArgument!;
        if (MatchArgument(action, "A") == 1)
        {
            taken.Add((action, [explicitArgument]));
            return null;
        }

        if (IsIgnoredExplicitArgument(current.OptionString, current.Separator, explicitArgument))
        {
            throw new ArgumentError(action, $"ignored explicit argument {PythonText.Repr(explicitArgument)}");
        }

        taken.Add((action, []));
        return NextCombinedOption(explicitArgument);
    }

    // A flag's explicit argument is an error unless it is more single-dash flags: "-xyz".
    private static bool IsIgnoredExplicitArgument(string optionString, string? separator, string explicitArgument) =>
        optionString[1] == '-' || separator == "=" || explicitArgument.Length == 0 || explicitArgument[0] == '-';

    // "-xyz" after the flag -x: -y with "z", or an unknown -y kept as an extra.
    private OptionMatch? NextCombinedOption(string explicitArgument)
    {
        string optionString = "-" + explicitArgument[0];
        ParserAction? next = parser.FindOption(optionString);
        if (next is null)
        {
            extras.Add("-" + explicitArgument);
            return null;
        }

        string rest = explicitArgument[1..];
        if (rest.Length == 0)
        {
            return new OptionMatch(next, optionString, null, null);
        }

        return rest[0] == '=' ? new OptionMatch(next, optionString, "=", rest[1..]) : new OptionMatch(next, optionString, string.Empty, rest);
    }

    private int ConsumePositionals(int start)
    {
        List<int> counts = MatchPartial(pattern[start..]);
        for (int index = 0; index < counts.Count; index++)
        {
            List<string> strings = arguments.GetRange(start, counts[index]);
            if (pattern.IndexOf('-', start, counts[index]) >= 0)
            {
                strings.Remove("--");
            }

            start += counts[index];
            TakeAction(positionals[index], strings);
        }

        positionals.RemoveRange(0, counts.Count);
        return start;
    }

    // ArgumentParser._match_argument.
    private static int MatchArgument(ParserAction action, string selected)
    {
        Match match = Regex.Match(selected, "^" + NargsPattern(action), RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            throw new ArgumentError(action, ExpectedArgumentsMessage(action.Nargs));
        }

        return match.Groups[1].Length;
    }

    private static string ExpectedArgumentsMessage(ArgumentNargs nargs) => nargs.Kind switch
    {
        ArgumentNargsKind.Single => "expected one argument",
        ArgumentNargsKind.OneOrMore => "expected at least one argument",
        _ => nargs.Count == 1 ? "expected 1 argument" : $"expected {nargs.Count} arguments",
    };

    // ArgumentParser._match_arguments_partial.
    private List<int> MatchPartial(string selected)
    {
        for (int count = positionals.Count; count > 0; count--)
        {
            Match match = Regex.Match(selected, "^" + string.Concat(positionals.Take(count).Select(NargsPattern)), RegexOptions.CultureInvariant);
            if (match.Success)
            {
                return CountsOf(match, selected);
            }
        }

        return [];
    }

    // The group lengths, without trailing empty ones when an option follows the match.
    private static List<int> CountsOf(Match match, string selected)
    {
        List<int> counts = [.. match.Groups.Values.Skip(1).Select(group => group.Length)];
        if (selected.AsSpan(match.Length).StartsWith("O"))
        {
            // The first positional always takes the operand that starts the selection, so a non-zero count remains.
            while (counts[^1] == 0)
            {
                counts.RemoveAt(counts.Count - 1);
            }
        }

        return counts;
    }

    private void TakeAction(ParserAction action, List<string> strings)
    {
        seen.Add(action);
        object? value = ValuesOf(action, strings);
        switch (action.Kind)
        {
            case ArgumentAction.Help:
                throw new ParserExit(parser.FormatHelp());
            case ArgumentAction.Version:
                throw new ParserExit(parser.FormatVersion(action.Version));
            case ArgumentAction.StoreTrue:
                values[action.Dest!] = true;
                break;
            case ArgumentAction.StoreFalse:
                values[action.Dest!] = false;
                break;
            case ArgumentAction.Append:
                values[action.Dest!] = AppendedItems(values[action.Dest!], value);
                break;
            default:
                values[action.Dest!] = value;
                break;
        }
    }

    // _AppendAction.__call__ and _copy_items (Lib/argparse.py lines 1097-1101 and 140-149): a copy of the items so far (None is an empty list) with the value added.
    private static List<object?> AppendedItems(object? items, object? value)
    {
        List<object?> copy = items is IEnumerable<object?> list ? [.. list] : [];
        copy.Add(value);
        return copy;
    }

    // ArgumentParser._get_values.
    private static object? ValuesOf(ParserAction action, List<string> strings) => strings.Count switch
    {
        0 => ValueWithoutStrings(action),
        1 when action.Nargs.Kind is ArgumentNargsKind.Single or ArgumentNargsKind.Optional => CheckedConvert(action, strings[0]),
        _ => strings.Select(text => CheckedConvert(action, text)).ToList(),
    };

    private static object? ValueWithoutStrings(ParserAction action) => action.Nargs.Kind switch
    {
        ArgumentNargsKind.Optional => ValueWithoutOptionalString(action),
        ArgumentNargsKind.ZeroOrMore when action.IsPositional => action.Default ?? new List<object?>(),
        _ => new List<object?>(),
    };

    private static object? ValueWithoutOptionalString(ParserAction action)
    {
        object? value = action.IsPositional ? action.Default : action.Const;
        return value is string text ? Convert(action, text) : value;
    }

    private static object? CheckedConvert(ParserAction action, string text)
    {
        object? value = Convert(action, text);
        if (action.Choices is not null && !action.Choices.Contains(value))
        {
            string choices = string.Join(", ", action.Choices.Select(choice => PythonText.Repr(PythonText.Str(choice))));
            throw new ArgumentError(action, $"invalid choice: {PythonText.Repr(PythonText.Str(value))} (choose from {choices})");
        }

        return value;
    }

    // ArgumentParser._get_value.
    private static object? Convert(ParserAction action, string text)
    {
        if (action.Type is null)
        {
            return text;
        }

        return action.Type.Convert(text)
            ?? throw new ArgumentError(action, $"invalid {action.Type.Name} value: {PythonText.Repr(text)}");
    }

    // The end of _parse_known_args: string defaults go through type=, then required arguments.
    private void ApplyUnseenDefaults()
    {
        List<string> required = [];
        foreach (ParserAction action in parser.Actions.Where(action => !seen.Contains(action)))
        {
            if (action.Required)
            {
                required.Add(action.Name);
            }
            else if (action.Default is string text && ReferenceEquals(values[action.Dest!], text))
            {
                values[action.Dest!] = Convert(action, text);
            }
        }

        if (required.Count > 0)
        {
            throw new ArgumentError(null, "the following arguments are required: " + string.Join(", ", required));
        }
    }
}
