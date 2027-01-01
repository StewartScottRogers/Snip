using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>How differences are written.</summary>
internal enum DiffFormat
{
    /// <summary>The default: <c>2a3</c> and lines marked <c>&lt;</c> and <c>&gt;</c>.</summary>
    Normal,

    /// <summary><c>-c</c>: hunks of the first file's lines and the second's.</summary>
    Context,

    /// <summary><c>-u</c>: hunks of both files' lines together.</summary>
    Unified,

    /// <summary><c>-e</c>: a script for <c>ed</c>.</summary>
    Ed,

    /// <summary><c>-f</c>: the ed script's commands in order.</summary>
    ForwardEd,

    /// <summary><c>-n</c>: RCS's format.</summary>
    Rcs,

    /// <summary><c>-y</c>: both files' lines side by side.</summary>
    SideBySide,

    /// <summary><c>-D</c> and the group and line formats: both files as groups of lines.</summary>
    Grouped,
}

/// <summary>When the output is coloured, as <c>--color</c>.</summary>
internal enum DiffColourChoice
{
    /// <summary>Never, the default.</summary>
    Never,

    /// <summary>Always.</summary>
    Always,

    /// <summary>When standard output is a terminal.</summary>
    Auto,
}

/// <summary>How the files' lines are written.</summary>
/// <param name="ExpandTabs">Whether tabs are written as spaces, as <c>-t</c>.</param>
/// <param name="InitialTab">Whether a tab follows each line's mark, as <c>-T</c>.</param>
/// <param name="SuppressBlankEmpty">Whether no white space is written before an empty line.</param>
/// <param name="TabSize">The columns between tab stops.</param>
internal sealed record DiffLineStyle(bool ExpandTabs = false, bool InitialTab = false, bool SuppressBlankEmpty = false, int TabSize = 8);

/// <summary>How <c>-y</c> lays its columns out.</summary>
/// <param name="Width">The columns of the whole output, as <c>-W</c>.</param>
/// <param name="LeftColumn">Whether a common line is written once, as <c>--left-column</c>.</param>
/// <param name="SuppressCommonLines">Whether common lines are left out, as <c>--suppress-common-lines</c>.</param>
internal sealed record SideBySideStyle(long Width = 130, bool LeftColumn = false, bool SuppressCommonLines = false);

/// <summary>What a command line asks for.</summary>
internal sealed record DiffOptions
{
    /// <summary>Gets what <c>--help</c> or <c>--version</c> writes; when it is not <see langword="null"/>, nothing is compared.</summary>
    public string? Answer { get; init; }

    /// <summary>Gets the operands.</summary>
    public IReadOnlyList<string> Operands { get; init; } = [];

    /// <summary>Gets the file every operand is compared from, as <c>--from-file</c>.</summary>
    public string? FromFile { get; init; }

    /// <summary>Gets the file every operand is compared to, as <c>--to-file</c>.</summary>
    public string? ToFile { get; init; }

    /// <summary>Gets how differences are written.</summary>
    public DiffFormat Format { get; init; }

    /// <summary>Gets the lines of context of the context and unified formats; 0 for the others.</summary>
    public int Context { get; init; }

    /// <summary>Gets how many lines of the common beginning and end are compared too.</summary>
    public int Horizon { get; init; }

    /// <summary>Gets a value indicating whether directories found in directories are compared too.</summary>
    public bool Recursive { get; init; }

    /// <summary>Gets a value indicating whether only that files differ is said.</summary>
    public bool Brief { get; init; }

    /// <summary>Gets a value indicating whether files that are the same are said to be.</summary>
    public bool ReportIdentical { get; init; }

    /// <summary>Gets a value indicating whether a file that is not there is compared as an empty one.</summary>
    public bool NewFile { get; init; }

    /// <summary>Gets a value indicating whether a first file that is not there is compared as an empty one.</summary>
    public bool UnidirectionalNewFile { get; init; }

    /// <summary>Gets a value indicating whether every file is compared as text.</summary>
    public bool Text { get; init; }

    /// <summary>Gets a value indicating whether a CR before a newline is taken away.</summary>
    public bool StripTrailingCr { get; init; }

    /// <summary>Gets a value indicating whether <c>--binary</c> was given, which changes what the Windows build reads.</summary>
    public bool Binary { get; init; }

    /// <summary>Gets a value indicating whether the time is taken to find a smallest set of changes.</summary>
    public bool Minimal { get; init; }

    /// <summary>Gets what two lines may differ in and still be equal.</summary>
    public LineIgnore Ignore { get; init; }

    /// <summary>Gets a value indicating whether changes of empty lines alone are ignored.</summary>
    public bool IgnoreBlankLines { get; init; }

    /// <summary>Gets the expressions of <c>-I</c>: changes of lines they match alone are ignored.</summary>
    public IReadOnlyList<LinePattern> IgnorePatterns { get; init; } = [];

    /// <summary>Gets the expressions whose last match before a hunk heads it, as <c>-F</c> and <c>-p</c>.</summary>
    public IReadOnlyList<LinePattern> HeadingPatterns { get; init; } = [];

    /// <summary>Gets how the files' lines are written.</summary>
    public DiffLineStyle Style { get; init; } = new();

    /// <summary>Gets the group and line formats; <see langword="null"/> unless the format is <see cref="DiffFormat.Grouped"/>.</summary>
    public DiffFormats? Formats { get; init; }

    /// <summary>Gets when the output is coloured.</summary>
    public DiffColourChoice Colour { get; init; }

    /// <summary>Gets the colours of <c>--palette</c>.</summary>
    public string? Palette { get; init; }

    /// <summary>Gets how <c>-y</c> lays its columns out.</summary>
    public SideBySideStyle Columns { get; init; } = new();

    /// <summary>Gets a value indicating whether names in directories are matched ignoring the case of letters.</summary>
    public bool IgnoreFileNameCase { get; init; }

    /// <summary>Gets a value indicating whether each comparison's output goes through <c>pr</c>, as <c>-l</c>.</summary>
    public bool Paginate { get; init; }

    /// <summary>Gets a value indicating whether a symbolic link is compared as itself, as <c>--no-dereference</c>.</summary>
    public bool NoDereference { get; init; }

    /// <summary>Gets the name the compared directories' names start at, as <c>-S</c>.</summary>
    public string? StartingFile { get; init; }

    /// <summary>Gets the names shown in place of the files', the first file's first.</summary>
    public IReadOnlyList<string> Labels { get; init; } = [];

    /// <summary>Gets the patterns whose names are not compared in directories.</summary>
    public IReadOnlyList<ExcludePattern> Excludes { get; init; } = [];

    /// <summary>Gets the files that hold more such patterns.</summary>
    public IReadOnlyList<ExcludePattern> ExcludeFiles { get; init; } = [];

    /// <summary>Gets the options as they were written, which head each difference found in a directory.</summary>
    public IReadOnlyList<string> Written { get; init; } = [];

    /// <summary>Gets a value indicating whether files with different bytes can be equal.</summary>
    public bool IgnoresSomething =>
        Ignore != LineIgnore.None || StripTrailingCr || IgnoreBlankLines || IgnorePatterns.Count > 0;
}
