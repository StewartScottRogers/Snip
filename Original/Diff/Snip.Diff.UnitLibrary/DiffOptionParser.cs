namespace Snip.Diff;

/// <summary>
/// Reads the command line as GNU's <c>getopt_long</c> does: options may follow operands, short options cluster, a long option may
/// be cut short while only one begins so, and <c>--</c> ends the options. An option of GNU diff that is not ported ends the run
/// saying so. <c>--help</c> and <c>--version</c> end the reading where they stand, as in GNU diff (ADR-0596). The words of a refused command line are the pinned binaries': the Windows build words an unknown option differently
/// from the Linux one. One parser reads one command line.
/// </summary>
/// <param name="windows">Whether to word refusals as the Windows build does.</param>
/// <param name="names">The locale's quoting of names.</param>
internal sealed class DiffOptionParser(bool windows, DiffNames names)
{
    // GNU diff's short options, and those of them that take a value.
    private const string ShortOptions = "abBcCdDeEfFhHiIlLnNpPqrsStTuUvwWxXyZ0123456789";
    private const string ShortOptionsWithValue = "CDFILSUWxX";

    // GNU diff's long options in the order the pinned binary lists them; = after one that requires a value, ? after one that may have one.
    private static readonly string[] LongOptions =
    [
        "binary", "brief", "changed-group-format=", "color?", "context?", "ed", "exclude=", "exclude-from=", "expand-tabs",
        "forward-ed", "from-file=", "help", "horizon-lines=", "ifdef=", "ignore-all-space", "ignore-blank-lines", "ignore-case",
        "ignore-file-name-case", "ignore-matching-lines=", "ignore-space-change", "ignore-tab-expansion", "ignore-trailing-space",
        "inhibit-hunk-merge", "initial-tab", "label=", "left-column", "line-format=", "minimal", "new-file", "new-group-format=",
        "new-line-format=", "no-dereference", "no-ignore-file-name-case", "normal", "old-group-format=", "old-line-format=",
        "paginate", "palette=", "rcs", "recursive", "report-identical-files", "sdiff-merge-assist", "show-c-function",
        "show-function-line=", "side-by-side", "speed-large-files", "starting-file=", "strip-trailing-cr", "suppress-blank-empty",
        "suppress-common-lines", "tabsize=", "text", "to-file=", "unchanged-group-format=", "unchanged-line-format=",
        "unidirectional-new-file", "unified?", "version", "width=",
    ];

    // The long name of each ported short option; -c and -u are --context and --unified with no length.
    private static readonly Dictionary<char, string> LongNames = new()
    {
        ['a'] = "text",
        ['b'] = "ignore-space-change",
        ['B'] = "ignore-blank-lines",
        ['c'] = "context",
        ['C'] = "context",
        ['d'] = "minimal",
        ['D'] = "ifdef",
        ['e'] = "ed",
        ['E'] = "ignore-tab-expansion",
        ['f'] = "forward-ed",
        ['F'] = "show-function-line",
        ['i'] = "ignore-case",
        ['I'] = "ignore-matching-lines",
        ['l'] = "paginate",
        ['L'] = "label",
        ['n'] = "rcs",
        ['N'] = "new-file",
        ['p'] = "show-c-function",
        ['P'] = "unidirectional-new-file",
        ['q'] = "brief",
        ['r'] = "recursive",
        ['s'] = "report-identical-files",
        ['S'] = "starting-file",
        ['t'] = "expand-tabs",
        ['T'] = "initial-tab",
        ['u'] = "unified",
        ['U'] = "unified",
        ['v'] = "version",
        ['w'] = "ignore-all-space",
        ['W'] = "width",
        ['x'] = "exclude",
        ['X'] = "exclude-from",
        ['y'] = "side-by-side",
        ['Z'] = "ignore-trailing-space",
    };

    private readonly List<string> operands = [];
    private readonly List<string> written = [];
    private readonly DiffOptionsBuilder builder = new(names);

    // What --help or --version writes, once one of them is read.
    private string? answer;

    /// <summary>Reads a command line.</summary>
    /// <param name="arguments">The arguments after <c>diff</c>.</param>
    /// <returns>What it asks for.</returns>
    /// <exception cref="DiffTroubleException">The command line is refused.</exception>
    public DiffOptions Parse(IReadOnlyList<string> arguments)
    {
        Queue<string> left = new(arguments);
        while (answer is null && left.TryDequeue(out string? argument))
        {
            if (argument == "--")
            {
                written.Add(argument);
                operands.AddRange(left);
                break;
            }

            ReadArgument(argument, left);
        }

        return answer is null ? Built(arguments) : new DiffOptions { Answer = answer };
    }

    private DiffOptions Built(IReadOnlyList<string> arguments)
    {
        DiffOptions options = builder.Build(operands, written);
        CheckOperands(options, arguments);
        return options;
    }

    // Two operands, unless --from-file or --to-file gives one side, when there may be any number.
    private void CheckOperands(DiffOptions options, IReadOnlyList<string> arguments)
    {
        string?[] files = [options.FromFile, options.ToFile];
        int given = files.Count(file => file is not null);
        if (given == 2)
        {
            throw new DiffTroubleException("diff: --from-file and --to-file both specified\n");
        }

        if (given == 0)
        {
            CheckTwoOperands(arguments);
        }
    }

    private void CheckTwoOperands(IReadOnlyList<string> arguments)
    {
        if (operands.Count < 2)
        {
            throw Usage($"missing operand after {names.Quoted(arguments.Count > 0 ? arguments[^1] : "diff")}");
        }

        if (operands.Count > 2)
        {
            throw Usage($"extra operand {names.Quoted(operands[2])}");
        }
    }

    private void ReadArgument(string argument, Queue<string> left)
    {
        if (argument.Length < 2 || argument[0] != '-')
        {
            operands.Add(argument);
            return;
        }

        written.Add(argument);
        if (argument[1] == '-')
        {
            ReadLong(argument[2..], left);
        }
        else
        {
            ReadCluster(argument, left);
        }
    }

    private void ReadCluster(string argument, Queue<string> left)
    {
        int index = 1;
        while (index < argument.Length && ReadLetter(argument, index, left))
        {
            index++;
        }
    }

    // Reads one letter of a cluster; false when the rest is not read, being its value or following -v.
    private bool ReadLetter(string argument, int index, Queue<string> left)
    {
        char option = argument[index];
        if (!ShortOptions.Contains(option, StringComparison.Ordinal))
        {
            throw Invalid(windows ? $"diff: unknown option -- {option}" : $"diff: invalid option -- '{option}'");
        }

        if (ShortOptionsWithValue.Contains(option, StringComparison.Ordinal))
        {
            string attached = argument[(index + 1)..];
            TakeShort(option, attached.Length > 0 ? attached : NextValue(option, left));
            return false;
        }

        TakeSwitch(option);
        return answer is null;
    }

    private void TakeSwitch(char option)
    {
        if (char.IsAsciiDigit(option))
        {
            builder.TakeDigit(option);
        }
        else
        {
            TakeShort(option, null);
        }
    }

    private void TakeShort(char option, string? value)
    {
        if (!LongNames.TryGetValue(option, out string? name) || !Take(name, value))
        {
            throw NotPorted($"-{option}");
        }
    }

    private string NextValue(char option, Queue<string> left)
    {
        if (!left.TryDequeue(out string? next))
        {
            throw Invalid(windows ? $"diff: option requires an argument -- {option}" : $"diff: option requires an argument -- '{option}'");
        }

        written.Add(next);
        return next;
    }

    private void ReadLong(string text, Queue<string> left)
    {
        int equals = text.IndexOf('=', StringComparison.Ordinal);
        string specification = Find(equals < 0 ? text : text[..equals], text);
        string name = specification.TrimEnd('=', '?');
        string? attached = equals < 0 ? null : text[(equals + 1)..];
        if (!Take(name, ValueOf(specification[^1], name, attached, left)))
        {
            throw NotPorted($"--{name}");
        }
    }

    // Whether the option is ported. --help and --version are the parser's own: they end the reading.
    private bool Take(string name, string? value)
    {
        answer = name switch
        {
            "help" => DiffHelpText.Help,
            "version" => DiffHelpText.Version,
            _ => null,
        };
        return answer is not null || builder.Take(name, value);
    }

    // The value a long option has: what follows its =, or for one that requires a value the next argument.
    private string? ValueOf(char kind, string name, string? attached, Queue<string> left)
    {
        if (kind == '=')
        {
            if (attached is not null)
            {
                return attached;
            }

            string next = left.TryDequeue(out string? value) ? value : throw MissingValue(name);
            written.Add(next);
            return next;
        }

        return kind == '?' || attached is null ? attached : throw UnwantedValue(name);
    }

    private DiffTroubleException UnwantedValue(string name) =>
        Invalid(windows ? $"diff: option doesn't take an argument -- {name}" : $"diff: option '--{name}' doesn't allow an argument");

    // The long option a name means: itself, or the only one it begins.
    private string Find(string name, string text)
    {
        string[] begun = [.. LongOptions.Where(option => option.StartsWith(name, StringComparison.Ordinal))];
        string? exact = Array.Find(begun, option => option.TrimEnd('=', '?') == name);
        if (exact is not null)
        {
            return exact;
        }

        return begun.Length switch
        {
            1 => begun[0],
            0 => throw Invalid(windows ? $"diff: unknown option -- {text}" : $"diff: unrecognized option '--{text}'"),
            _ => throw Ambiguous(text, begun),
        };
    }

    private DiffTroubleException Ambiguous(string text, string[] begun)
    {
        string possibilities = string.Concat(begun.Select(option => $" '--{option.TrimEnd('=', '?')}'"));
        return Invalid(windows ? $"diff: ambiguous option -- {text}" : $"diff: option '--{text}' is ambiguous; possibilities:{possibilities}");
    }

    private DiffTroubleException MissingValue(string name) =>
        Invalid(windows ? $"diff: option requires an argument -- {name}" : $"diff: option '--{name}' requires an argument");

    /// <summary>The refusal of a command line that names no option wrongly.</summary>
    /// <param name="complaint">What is wrong.</param>
    /// <returns>The complaint, pointing to the help.</returns>
    public static DiffTroubleException Usage(string complaint) => Invalid($"diff: {complaint}");

    private static DiffTroubleException Invalid(string line) => new($"{line}\ndiff: Try 'diff --help' for more information.\n");

    private static DiffTroubleException NotPorted(string option) =>
        new($"snip diff: the option '{option}' is not yet ported from GNU diff.\n");
}
