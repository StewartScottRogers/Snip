using System.Globalization;
using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>
/// What each option of <c>snip diff</c> means, gathered as they are read. An option is known by its long name; one that is not
/// here is not ported.
/// </summary>
/// <param name="names">Quotes a refused expression, and says whether the locale is a UTF-8 one, which expressions follow.</param>
internal sealed class DiffOptionsBuilder(DiffNames names)
{
    private const int DefaultContext = 3;
    /// <summary>The widest <c>-y</c> output: a wider one would write nothing but blanks without end.</summary>
    public const int WidestOutput = 1_000_000;

    /// <summary>The longest <c>--palette</c> that is coloured with: its values are written around every line.</summary>
    public const int LongestPalette = 4096;

    private const string CFunction = "^[[:alpha:]$_]";

    // The four group formats and the three line formats, by their long names.
    private const string OldGroup = "old-group-format";
    private const string NewGroup = "new-group-format";
    private const string UnchangedGroup = "unchanged-group-format";
    private const string ChangedGroup = "changed-group-format";
    private const string OldLine = "old-line-format";
    private const string NewLine = "new-line-format";
    private const string UnchangedLine = "unchanged-line-format";

    // No file has as many lines as this, and twice it still fits an int.
    private const int Longest = int.MaxValue / 4;

    // The options that take no value.
    private static readonly Dictionary<string, Action<DiffOptionsBuilder>> Switches = new()
    {
        ["brief"] = builder => builder.found = builder.found with { Brief = true },
        ["report-identical-files"] = builder => builder.found = builder.found with { ReportIdentical = true },
        ["recursive"] = builder => builder.found = builder.found with { Recursive = true },
        ["new-file"] = builder => builder.found = builder.found with { NewFile = true },
        ["unidirectional-new-file"] = builder => builder.found = builder.found with { UnidirectionalNewFile = true },
        ["text"] = builder => builder.found = builder.found with { Text = true },
        ["strip-trailing-cr"] = builder => builder.found = builder.found with { StripTrailingCr = true },
        ["minimal"] = builder => builder.found = builder.found with { Minimal = true },
        ["ignore-case"] = builder => builder.Ignore(LineIgnore.Case),
        ["ignore-all-space"] = builder => builder.Ignore(LineIgnore.AllSpace),
        ["ignore-space-change"] = builder => builder.Ignore(LineIgnore.SpaceChange),
        ["ignore-trailing-space"] = builder => builder.Ignore(LineIgnore.TrailingSpace),
        ["ignore-tab-expansion"] = builder => builder.Ignore(LineIgnore.TabExpansion),
        ["ignore-blank-lines"] = builder => builder.found = builder.found with { IgnoreBlankLines = true },
        ["ignore-file-name-case"] = builder => builder.found = builder.found with { IgnoreFileNameCase = true },
        ["no-ignore-file-name-case"] = builder => builder.found = builder.found with { IgnoreFileNameCase = false },
        ["expand-tabs"] = builder => builder.Style(style => style with { ExpandTabs = true }),
        ["initial-tab"] = builder => builder.Style(style => style with { InitialTab = true }),
        ["suppress-blank-empty"] = builder => builder.Style(style => style with { SuppressBlankEmpty = true }),
        ["show-c-function"] = builder => builder.ShowCFunction(),
        ["normal"] = builder => builder.SetFormat(DiffFormat.Normal),
        ["ed"] = builder => builder.SetFormat(DiffFormat.Ed),
        ["forward-ed"] = builder => builder.SetFormat(DiffFormat.ForwardEd),
        ["rcs"] = builder => builder.SetFormat(DiffFormat.Rcs),
        ["side-by-side"] = builder => builder.SetFormat(DiffFormat.SideBySide),
        ["left-column"] = builder => builder.Columns(columns => columns with { LeftColumn = true }),
        ["suppress-common-lines"] = builder => builder.Columns(columns => columns with { SuppressCommonLines = true }),

        ["binary"] = builder => builder.found = builder.found with { Binary = true },
        ["paginate"] = builder => builder.found = builder.found with { Paginate = true },
        ["no-dereference"] = builder => builder.found = builder.found with { NoDereference = true },
    };

    // The options that require a value.
    private static readonly Dictionary<string, Action<DiffOptionsBuilder, string>> Valued = new()
    {
        ["label"] = (builder, value) => builder.AddLabel(value),
        ["exclude"] = (builder, value) => builder.excludes.Add(new ExcludePattern(value, builder.found.IgnoreFileNameCase)),
        ["exclude-from"] = (builder, value) => builder.excludeFiles.Add(new ExcludePattern(value, builder.found.IgnoreFileNameCase)),
        ["starting-file"] = (builder, value) =>
            builder.found = builder.found with { StartingFile = builder.Only("-S", builder.found.StartingFile, value) },
        ["from-file"] = (builder, value) =>
            builder.found = builder.found with { FromFile = builder.Only("--from-file", builder.found.FromFile, value) },
        ["to-file"] = (builder, value) =>
            builder.found = builder.found with { ToFile = builder.Only("--to-file", builder.found.ToFile, value) },
        ["show-function-line"] = (builder, value) => builder.headings.Add(builder.Compile(value)),
        ["ignore-matching-lines"] = (builder, value) => builder.ignored.Add(builder.Compile(value)),
        ["horizon-lines"] = (builder, value) => builder.horizon = Math.Max(builder.horizon, builder.Length(value, "horizon")),
        ["tabsize"] = (builder, value) => builder.SetTabSize(value),
        ["width"] = (builder, value) => builder.SetWidth(value),
        ["palette"] = (builder, value) => builder.found = builder.found with { Palette = value },
        ["ifdef"] = (builder, value) => builder.SetIfdef(value),
        ["line-format"] = (builder, value) => builder.SetFormats("--line-format", value, OldLine, NewLine, UnchangedLine),
        [OldGroup] = (builder, value) => builder.SetFormats($"--{OldGroup}", value, OldGroup),
        [NewGroup] = (builder, value) => builder.SetFormats($"--{NewGroup}", value, NewGroup),
        [UnchangedGroup] = (builder, value) => builder.SetFormats($"--{UnchangedGroup}", value, UnchangedGroup),
        [ChangedGroup] = (builder, value) => builder.SetFormats($"--{ChangedGroup}", value, ChangedGroup),
        [OldLine] = (builder, value) => builder.SetFormats($"--{OldLine}", value, OldLine),
        [NewLine] = (builder, value) => builder.SetFormats($"--{NewLine}", value, NewLine),
        [UnchangedLine] = (builder, value) => builder.SetFormats($"--{UnchangedLine}", value, UnchangedLine),
    };

    // -c and -u, which may have a length.
    private static readonly Dictionary<string, DiffFormat> Contextual = new()
    {
        ["context"] = DiffFormat.Context,
        ["unified"] = DiffFormat.Unified,
    };

    private readonly List<string> labels = [];
    private readonly List<ExcludePattern> excludes = [];
    private readonly List<ExcludePattern> excludeFiles = [];
    private readonly List<LinePattern> headings = [];
    private readonly List<LinePattern> ignored = [];
    private readonly Dictionary<string, string> formats = [];
    private DiffOptions found = new();
    private DiffFormat? format;
    private bool showCFunction;
    private int horizon;
    private int? tabSize;
    private long? width;

    // The length -C, -U or a long option gave, the one -c or -u stands for, and the one written as digits.
    private int? givenContext;
    private int plainContext;
    private int? digits;
    private bool lastWasDigit;

    /// <summary>Takes an option.</summary>
    /// <param name="name">Its long name.</param>
    /// <param name="value">Its value, or <see langword="null"/>.</param>
    /// <returns><see langword="false"/> when it is not ported.</returns>
    public bool Take(string name, string? value)
    {
        lastWasDigit = false;
        if (Contextual.TryGetValue(name, out DiffFormat contextual))
        {
            ShowContext(contextual, value);
        }
        else if (name == "color")
        {
            SetColour(value);
        }
        else if (Switches.TryGetValue(name, out Action<DiffOptionsBuilder>? apply))
        {
            apply(this);
        }
        else if (Valued.TryGetValue(name, out Action<DiffOptionsBuilder, string>? take))
        {
            take(this, value!);
        }
        else
        {
            return false;
        }

        return true;
    }

    /// <summary>Takes a digit of an obsolete length of context, such as <c>-5</c>.</summary>
    /// <param name="digit">The digit.</param>
    public void TakeDigit(char digit)
    {
        long before = lastWasDigit ? digits!.Value : 0;
        digits = (int)Math.Min((before * 10) + (digit - '0'), Longest);
        lastWasDigit = true;
    }

    /// <summary>What the options ask for.</summary>
    /// <param name="operands">The operands.</param>
    /// <param name="written">The options as they were written.</param>
    /// <returns>The options.</returns>
    public DiffOptions Build(IReadOnlyList<string> operands, IReadOnlyList<string> written)
    {
        DiffFormat chosen = format ?? (showCFunction ? DiffFormat.Context : DiffFormat.Normal);
        int context = chosen is DiffFormat.Context or DiffFormat.Unified ? ContextLines() : 0;
        CheckWidth(chosen);
        CheckPalette();
        return found with
        {
            Formats = chosen == DiffFormat.Grouped ? ParsedFormats() : null,
            Operands = operands,
            Written = written,
            Format = chosen,
            Context = context,
            Horizon = Math.Max(horizon, context),
            Labels = labels,
            Excludes = excludes,
            ExcludeFiles = excludeFiles,
            IgnorePatterns = ignored,
            HeadingPatterns = headings,
            Style = Sized(found.Style),
            Columns = Sized(found.Columns),
        };
    }

    private DiffLineStyle Sized(DiffLineStyle style) => style with { TabSize = tabSize ?? style.TabSize };

    private SideBySideStyle Sized(SideBySideStyle columns) => columns with { Width = width ?? columns.Width };

    // Of several lengths, diff shows the longest; digits stand alone unless a length was given in full.
    private int ContextLines()
    {
        if (digits is not { } written)
        {
            return givenContext is { } only ? Math.Max(only, plainContext) : DefaultContext;
        }

        return givenContext is { } given ? Math.Max(Math.Max(given, written), plainContext) : written;
    }

    private void ShowContext(DiffFormat contextual, string? value)
    {
        if (value is null)
        {
            plainContext = DefaultContext;
        }
        else
        {
            givenContext = Math.Max(givenContext ?? 0, value.Length == 0 ? 0 : Length(value, "context"));
        }

        SetFormat(contextual);
    }

    private void SetFormat(DiffFormat chosen)
    {
        if (format is { } before && before != chosen)
        {
            throw DiffOptionParser.Usage("conflicting output style options");
        }

        format = chosen;
    }

    private void Ignore(LineIgnore ignore) => found = found with { Ignore = found.Ignore | ignore };

    // --color alone is auto.
    private void SetColour(string? value)
    {
        DiffColourChoice choice = value switch
        {
            null or "auto" => DiffColourChoice.Auto,
            "always" => DiffColourChoice.Always,
            "never" => DiffColourChoice.Never,
            _ => throw DiffOptionParser.Usage($"invalid color {names.Quoted(value)}"),
        };
        found = found with { Colour = choice };
    }

    private void CheckPalette()
    {
        if (found.Colour != DiffColourChoice.Never && found.Palette?.Length > LongestPalette)
        {
            throw new DiffTroubleException($"snip diff: a palette over {LongestPalette} characters is not coloured with.\n");
        }
    }

    // -D NAME is the four group formats that put #ifdef around what differs. They are set in the order diff's complaint of a
    // conflict was measured to name them in: unchanged, old, new, changed.
    private void SetIfdef(string name)
    {
        SetFormats("-D", "%=", UnchangedGroup);
        SetFormats("-D", $"#ifndef {name}\n%<#endif /* ! {name} */\n", OldGroup);
        SetFormats("-D", $"#ifdef {name}\n%>#endif /* {name} */\n", NewGroup);
        SetFormats("-D", $"#ifndef {name}\n%<#else /* {name} */\n%>#endif /* {name} */\n", ChangedGroup);
    }

    private void SetFormats(string option, string value, params string[] kinds)
    {
        SetFormat(DiffFormat.Grouped);
        foreach (string kind in kinds)
        {
            if (formats.TryGetValue(kind, out string? before) && before != value)
            {
                throw DiffOptionParser.Usage($"conflicting {option} option value {names.Quoted(value)}");
            }

            formats[kind] = value;
        }
    }

    // A group format not given is the changed one's, if that is; a changed one not given is the old and then the new.
    private DiffFormats ParsedFormats()
    {
        string? changed = formats.GetValueOrDefault(ChangedGroup);
        string old = formats.GetValueOrDefault(OldGroup) ?? changed ?? "%<";
        string @new = formats.GetValueOrDefault(NewGroup) ?? changed ?? "%>";
        return new DiffFormats(
            FormatParser.Group(old),
            FormatParser.Group(@new),
            FormatParser.Group(changed ?? (old + @new)),
            FormatParser.Group(formats.GetValueOrDefault(UnchangedGroup, "%=")),
            LineFormat(OldLine),
            LineFormat(NewLine),
            LineFormat(UnchangedLine));
    }

    private IReadOnlyList<FormatPart> LineFormat(string kind) => FormatParser.Line(formats.GetValueOrDefault(kind, "%l\n"));

    private void Style(Func<DiffLineStyle, DiffLineStyle> change) => found = found with { Style = change(found.Style) };

    private void ShowCFunction()
    {
        showCFunction = true;
        headings.Add(Compile(CFunction));
    }

    private void Columns(Func<SideBySideStyle, SideBySideStyle> change) => found = found with { Columns = change(found.Columns) };

    // 0 for what is no number; a number past the largest is the largest, as diff reads a width.
    private static long Width(string value)
    {
        string number = Digits(value);
        if (long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out long size))
        {
            return size;
        }

        return number.Length > 0 && !number.AsSpan().ContainsAnyExceptInRange('0', '9') ? long.MaxValue : 0;
    }

    private void SetWidth(string value)
    {
        long size = Width(value);
        if (size == 0)
        {
            throw DiffOptionParser.Usage($"invalid width {names.Quoted(value)}");
        }

        if (width is { } before && before != size)
        {
            throw new DiffTroubleException("diff: conflicting width options\n");
        }

        width = size;
    }

    // Only -y uses the width, so only it refuses one.
    private void CheckWidth(DiffFormat chosen)
    {
        if (chosen == DiffFormat.SideBySide && width > WidestOutput)
        {
            throw new DiffTroubleException($"snip diff: a width over {WidestOutput} is not written side by side.\n");
        }
    }

    private LinePattern Compile(string pattern)
    {
        try
        {
            return LinePattern.Compile(pattern, names.IsUtf8Locale);
        }
        catch (FormatException refusal)
        {
            throw new DiffTroubleException($"diff: {names.InMessage(pattern)}: {refusal.Message}\n");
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

    private string Only(string option, string? before, string value) => before is null || before == value
        ? value
        : throw DiffOptionParser.Usage($"conflicting {option} option value {names.Quoted(value)}");

    private void SetTabSize(string value)
    {
        if (!int.TryParse(Digits(value), NumberStyles.None, CultureInfo.InvariantCulture, out int size) || size == 0)
        {
            throw DiffOptionParser.Usage($"invalid tabsize {names.Quoted(value)}");
        }

        if (tabSize is { } before && before != size)
        {
            throw new DiffTroubleException("diff: conflicting tabsize options\n");
        }

        tabSize = size;
    }

    // As strtoumax reads it: spaces and a plus sign may come first.
    private static string Digits(string value)
    {
        string digits = value.TrimStart();
        return digits.StartsWith('+') ? digits[1..] : digits;
    }

    // A number past the largest is the largest.
    private int Length(string value, string what)
    {
        string digits = Digits(value);
        if (digits.Length == 0 || !digits.All(char.IsAsciiDigit))
        {
            throw DiffOptionParser.Usage($"invalid {what} length {names.Quoted(value)}");
        }

        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int length) ? Math.Min(length, Longest) : Longest;
    }
}
