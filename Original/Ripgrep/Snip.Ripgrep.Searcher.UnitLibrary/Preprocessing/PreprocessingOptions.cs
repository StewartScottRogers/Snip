namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>Ripgrep's options that put a child process between a file and its search.</summary>
public sealed record PreprocessingOptions
{
    /// <summary>The <c>--pre</c> program; null for none.</summary>
    public string? Preprocessor { get; init; }

    /// <summary>The <c>--pre-glob</c> globs, in order.</summary>
    public IReadOnlyList<string> PreprocessorGlobs { get; init; } = [];

    /// <summary>Decompress compressed files (<c>-z/--search-zip</c>).</summary>
    public bool SearchZip { get; init; }

    /// <summary>Whether the globs are read as on Windows, where a backslash beside <c>**</c> separates (ADR-0518).</summary>
    public bool IsWindows { get; init; }

    /// <summary>Ripgrep's current directory, which <c>--pre-glob</c> globs are anchored to.</summary>
    public string WorkingDirectory { get; init; } = ".";
}
