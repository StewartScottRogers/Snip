using System.Globalization;
using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>
/// Reads the command line as GNU's <c>getopt_long</c> does: options may follow operands, short options cluster, a long option may
/// be cut short while only one begins so, and <c>--</c> ends the options. An option of GNU diff that is not ported ends the run
/// saying so. The words of a refused command line are the pinned binaries': the Windows build words an unknown option differently
/// from the Linux one. One parser reads one command line.
/// </summary>
/// <param name="windows">Whether to word refusals as the Windows build does.</param>
internal sealed class DiffOptionParser(bool windows)
{
    private const int DefaultContext = 3;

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

    // The ported options that take no value, by their long names.
    private static readonly Dictionary<string, Func<DiffOptions, DiffOptions>> Switches = new()
    {
        ["brief"] = options => options with { Brief = true },
        ["report-identical-files"] = options => options with { ReportIdentical = true },
        ["recursive"] = options => options with { Recursive = true },
        ["new-file"] = options => options with { NewFile = true },
        ["unidirectional-new-file"] = options => options with { UnidirectionalNewFile = true },
        ["text"] = options => options with { Text = true },
        ["strip-trailing-cr"] = options => options with { StripTrailingCr = true },
        ["ignore-case"] = options => options with { Ignore = options.Ignore | LineIgnore.Case },
        ["ignore-all-space"] = options => options with { Ignore = options.Ignore | LineIgnore.AllSpace },
        ["ignore-space-change"] = options => options with { Ignore = options.Ignore | LineIgnore.SpaceChange },
        ["ignore-trailing-space"] = options => options with { Ignore = options.Ignore | LineIgnore.TrailingSpace },
        ["ignore-tab-expansion"] = options => options with { Ignore = options.Ignore | LineIgnore.TabExpansion },
    };

    // The long name of each ported short option that takes no value; -u is -U with three lines.
    private static readonly Dictionary<char, string> ShortSwitches = new()
    {
        ['q'] = "brief",
        ['s'] = "report-identical-files",
        ['r'] = "recursive",
        ['N'] = "new-file",
        ['P'] = "unidirectional-new-file",
        ['a'] = "text",
        ['i'] = "ignore-case",
        ['w'] = "ignore-all-space",
        ['b'] = "ignore-space-change",
        ['Z'] = "ignore-trailing-space",
        ['E'] = "ignore-tab-expansion",
    };

    private readonly List<string> operands = [];
    private readonly List<string> written = [];
    private readonly List<string> labels = [];
    private readonly List<string> excludes = [];
    private readonly List<string> excludeFiles = [];
    private DiffOptions found = new(string.Empty, string.Empty, null);
    private int? context;
    private bool normal;

    /// <summary>Reads a command line.</summary>
    /// <param name="arguments">The arguments after <c>diff</c>.</param>
    /// <returns>What it asks for.</returns>
    /// <exception cref="DiffTroubleException">The command line is refused.</exception>
    public DiffOptions Parse(IReadOnlyList<string> arguments)
    {
        Queue<string> left = new(arguments);
        while (left.TryDequeue(out string? argument))
        {
            if (argument == "--")
            {
                written.Add(argument);
                operands.AddRange(left);
                break;
            }

            ReadArgument(argument, left);
        }

        if (operands.Count < 2)
        {
            throw Usage($"missing operand after '{(arguments.Count > 0 ? arguments[^1] : "diff")}'");
        }

        return operands.Count > 2
            ? throw Usage($"extra operand '{operands[2]}'")
            : found with
            {
                Old = operands[0],
                New = operands[1],
                Context = context,
                Labels = labels,
                Excludes = excludes,
                ExcludeFiles = excludeFiles,
                Written = written,
            };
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
        for (int index = 1; index < argument.Length; index++)
        {
            char option = argument[index];
            if (!ShortOptions.Contains(option, StringComparison.Ordinal))
            {
                throw Invalid(windows ? $"diff: unknown option -- {option}" : $"diff: invalid option -- '{option}'");
            }

            if (ShortOptionsWithValue.Contains(option, StringComparison.Ordinal))
            {
                ReadShortValue(option, argument[(index + 1)..], left);
                return;
            }

            ReadShortSwitch(option);
        }
    }

    private void ReadShortSwitch(char option)
    {
        if (option == 'u')
        {
            ShowContext(DefaultContext);
        }
        else if (ShortSwitches.TryGetValue(option, out string? name))
        {
            found = Switches[name](found);
        }
        else
        {
            throw NotPorted($"-{option}");
        }
    }

    private void ReadShortValue(char option, string attached, Queue<string> left) =>
        ApplyShortValue(option, attached.Length > 0 ? attached : NextValue(option, left));

    private string NextValue(char option, Queue<string> left)
    {
        if (!left.TryDequeue(out string? next))
        {
            throw Invalid(windows ? $"diff: option requires an argument -- {option}" : $"diff: option requires an argument -- '{option}'");
        }

        written.Add(next);
        return next;
    }

    private void ApplyShortValue(char option, string value)
    {
        switch (option)
        {
            case 'U':
                ShowContext(ContextLength(value));
                break;
            case 'L':
                AddLabel(value);
                break;
            case 'x':
                excludes.Add(value);
                break;
            case 'X':
                excludeFiles.Add(value);
                break;
            default:
                throw NotPorted($"-{option}");
        }
    }

    private void ReadLong(string text, Queue<string> left)
    {
        int equals = text.IndexOf('=', StringComparison.Ordinal);
        string specification = Find(equals < 0 ? text : text[..equals], text);
        string name = specification.TrimEnd('=', '?');
        string? attached = equals < 0 ? null : text[(equals + 1)..];
        ApplyLong(name, ValueOf(specification[^1], name, attached, left));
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

    private void ApplyLong(string name, string? value)
    {
        if (Switches.TryGetValue(name, out Func<DiffOptions, DiffOptions>? apply))
        {
            found = apply(found);
            return;
        }

        switch (name)
        {
            case "unified":
                ShowContext(string.IsNullOrEmpty(value) ? DefaultContext : ContextLength(value));
                break;
            case "normal":
                normal = true;
                RefuseTwoFormats();
                break;
            case "label":
                AddLabel(value!);
                break;
            case "exclude":
                excludes.Add(value!);
                break;
            case "exclude-from":
                excludeFiles.Add(value!);
                break;
            default:
                throw NotPorted($"--{name}");
        }
    }

    // Each side has one label; diff refuses a third without pointing to its help.
    private void AddLabel(string label)
    {
        if (labels.Count == 2)
        {
            throw new DiffTroubleException("diff: too many file label options\n");
        }

        labels.Add(label);
    }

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

    // Of several lengths, diff shows the longest.
    private void ShowContext(int length)
    {
        context = Math.Max(context ?? 0, length);
        RefuseTwoFormats();
    }

    private void RefuseTwoFormats()
    {
        if (normal && context is not null)
        {
            throw Usage("conflicting output style options");
        }
    }

    // As strtoumax reads it: spaces and a plus sign may come first, and a number past the largest is the largest.
    private static int ContextLength(string value)
    {
        string digits = value.TrimStart();
        digits = digits.StartsWith('+') ? digits[1..] : digits;
        if (digits.Length == 0 || !digits.All(char.IsAsciiDigit))
        {
            throw Usage($"invalid context length '{value}'");
        }

        // No file has as many lines as this, and twice it still fits an int.
        const int Longest = int.MaxValue / 4;
        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int length) ? Math.Min(length, Longest) : Longest;
    }

    private static DiffTroubleException Usage(string complaint) => Invalid($"diff: {complaint}");

    private static DiffTroubleException Invalid(string line) => new($"{line}\ndiff: Try 'diff --help' for more information.\n");

    private static DiffTroubleException NotPorted(string option) =>
        new($"snip diff: the option '{option}' is not yet ported from GNU diff.\n");
}
