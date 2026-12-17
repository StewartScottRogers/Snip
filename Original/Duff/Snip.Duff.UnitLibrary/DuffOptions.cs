using Snip.Duff.Grouping;

namespace Snip.Duff;

/// <summary>The settings duff 0.5.2's <c>main</c> parses into its globals, and the file operands.</summary>
internal sealed class DuffOptions
{
    /// <summary>Gets or sets a value indicating whether <c>-0</c> was given.</summary>
    public bool NullTerminate { get; set; }

    /// <summary>Gets or sets the last of <c>-H</c>, <c>-L</c> and <c>-P</c>.</summary>
    public DuffSymlinkMode SymlinkMode { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-a</c> was given.</summary>
    public bool AllFiles { get; set; }

    /// <summary>Gets or sets the <c>-d</c> digest.</summary>
    public DuffDigestAlgorithm DigestAlgorithm { get; set; } = DuffDigestAlgorithm.Sha1;

    /// <summary>Gets or sets a value indicating whether <c>-e</c> was given.</summary>
    public bool Excess { get; set; }

    /// <summary>Gets or sets the <c>-f</c> header format, or <see langword="null"/> for the default.</summary>
    public string? HeaderFormat { get; set; }

    /// <summary>Gets or sets the <c>-l</c> sample limit.</summary>
    public long SampleLimit { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-p</c> was given.</summary>
    public bool Physical { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-q</c> was given.</summary>
    public bool Quiet { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-r</c> was given.</summary>
    public bool Recursive { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-t</c> was given.</summary>
    public bool Thorough { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-z</c> was given.</summary>
    public bool IgnoreEmpty { get; set; }

    /// <summary>Gets the file operands, in order.</summary>
    public List<string> Operands { get; } = [];

    /// <summary>Gets the character that ends each file name read and written: <c>get_field_terminator</c>.</summary>
    public char Terminator => NullTerminate ? '\0' : '\n';
}
