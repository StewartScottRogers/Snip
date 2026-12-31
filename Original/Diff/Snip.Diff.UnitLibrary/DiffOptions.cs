using Snip.Diff.Comparison;

namespace Snip.Diff;

/// <summary>What a command line asks for.</summary>
/// <param name="Old">The first operand.</param>
/// <param name="New">The second operand.</param>
/// <param name="Context">The lines of context of the unified format, or <see langword="null"/> for the normal format.</param>
internal sealed record DiffOptions(string Old, string New, int? Context)
{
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

    /// <summary>Gets what two lines may differ in and still be equal.</summary>
    public LineIgnore Ignore { get; init; }

    /// <summary>Gets the names shown in place of the files', the first file's first.</summary>
    public IReadOnlyList<string> Labels { get; init; } = [];

    /// <summary>Gets the patterns whose names are not compared in directories.</summary>
    public IReadOnlyList<string> Excludes { get; init; } = [];

    /// <summary>Gets the files that hold more such patterns.</summary>
    public IReadOnlyList<string> ExcludeFiles { get; init; } = [];

    /// <summary>Gets the options as they were written, which head each difference found in a directory.</summary>
    public IReadOnlyList<string> Written { get; init; } = [];

    /// <summary>Gets a value indicating whether files with different bytes can be equal.</summary>
    public bool IgnoresSomething => Ignore != LineIgnore.None || StripTrailingCr;
}
