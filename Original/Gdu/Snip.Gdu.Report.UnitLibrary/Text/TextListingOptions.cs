namespace Snip.Gdu.Report.Text;

/// <summary>The options that decide how gdu's non-interactive text listing prints each line, as gdu prints it to a pipe (no colour).</summary>
public sealed record TextListingOptions
{
    /// <summary>Gets a value indicating whether the size shown is the apparent size rather than disk usage (<c>-a</c>).</summary>
    public bool ShowApparentSize { get; init; }

    /// <summary>Gets a value indicating whether a directory listing has an item count column (<c>-C</c>).</summary>
    public bool ShowItemCount { get; init; }

    /// <summary>Gets a value indicating whether a symbolic link in a directory listing shows <c>name -> target</c> (<c>--show-symlink-target</c>).</summary>
    public bool ShowSymlinkTarget { get; init; }

    /// <summary>Gets a value indicating whether sizes are raw byte counts without a unit (<c>--no-prefix</c>).</summary>
    public bool NoPrefix { get; init; }

    /// <summary>Gets a value indicating whether prefixes are decimal, powers of 1000 (<c>--si</c>).</summary>
    public bool UseSIPrefix { get; init; }

    /// <summary>Gets the one unit every size is shown in (<c>-k</c> is <see cref="FixedSizeUnit.Kilo"/>).</summary>
    public FixedSizeUnit FixedUnit { get; init; }

    /// <summary>Gets the block size sizes are counted in, rounded up, from <c>BLOCK_SIZE</c> or <c>BLOCKSIZE</c>; 0 counts no blocks.</summary>
    public long BlockSize { get; init; }

    /// <summary>Gets the text after a block count: the unit when <c>BLOCK_SIZE</c> named a unit without a number (<c>kB</c>), empty otherwise.</summary>
    public string BlockSuffix { get; init; } = string.Empty;

    /// <summary>Gets a value indicating whether the control characters of a name are written as text, as for a terminal (ADR-0415), rather than as they are.</summary>
    public bool ShowControlsAsText { get; init; }

    /// <summary>Gives a name, path or link target as a line shows it.</summary>
    /// <param name="name">The name.</param>
    internal string Shown(string name) => ShowControlsAsText ? ControlCharacterText.Format(name) : name;
}
