namespace Snip.Miller.Verbs.Output;

/// <summary>What <c>split</c>'s flags say.</summary>
internal sealed class SplitSettings
{
    /// <summary>Gets or sets the number <c>-n</c> or <c>-m</c> gave, whichever came last.</summary>
    public long Count { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-n</c> caps the records of each file.</summary>
    public bool CapsFileSize { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-m</c> deals the records out to that many files.</summary>
    public bool DealsOut { get; set; }

    /// <summary>Gets or sets the fields <c>-g</c> groups by, or <see langword="null"/> without it.</summary>
    public IReadOnlyList<string>? GroupByNames { get; set; }

    /// <summary>Gets or sets the start of each file name (<c>--prefix</c>).</summary>
    public string Prefix { get; set; } = "split";

    /// <summary>Gets or sets the end of each file name (<c>--suffix</c>), or <see langword="null"/> for the output format's name.</summary>
    public string? Suffix { get; set; }

    /// <summary>Gets or sets the folder to write in (<c>--folder</c>), empty for the current one.</summary>
    public string Folder { get; set; } = string.Empty;

    /// <summary>Gets or sets what joins the parts of a <c>-g</c> file name (<c>-j</c>).</summary>
    public string Joiner { get; set; } = "_";

    /// <summary>Gets or sets a value indicating whether files that exist are appended to (<c>-a</c>).</summary>
    public bool Appends { get; set; }

    /// <summary>Gets or sets a value indicating whether the records go on down the chain too (<c>-v</c>).</summary>
    public bool PassesRecordsOn { get; set; }

    /// <summary>Gets or sets a value indicating whether <c>-g</c> values are escaped in file names; <c>-e</c> turns it off.</summary>
    public bool EscapesValues { get; set; } = true;

    /// <summary>Gets how many of <c>-n</c>, <c>-m</c> and <c>-g</c> were given.</summary>
    public int ModeCount => new[] { this.CapsFileSize, this.DealsOut, this.GroupByNames is not null }.Count(given => given);
}
