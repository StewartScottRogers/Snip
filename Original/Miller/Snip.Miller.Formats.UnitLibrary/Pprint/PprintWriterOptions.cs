namespace Snip.Miller.Formats.Pprint;

/// <summary>The options that shape the PPRINT writer's output.</summary>
public sealed record PprintWriterOptions
{
    /// <summary>Gets whether each block is drawn in a border (<c>--barred</c>).</summary>
    public bool Barred { get; init; }

    /// <summary>Gets whether the border is drawn with Unicode box-drawing characters (<c>--barred-unicode</c>, which implies <see cref="Barred"/> on the command line).</summary>
    public bool BarredUnicode { get; init; }

    /// <summary>Gets whether every column is right-aligned (<c>--right</c>).</summary>
    public bool RightAlignAll { get; init; }

    /// <summary>Gets whether numeric values are right-aligned, and headers over all-numeric columns (<c>--right-align-numeric</c>).</summary>
    public bool RightAlignNumeric { get; init; }

    /// <summary>Gets whether the header lines are left out (<c>--headerless-csv-output</c>).</summary>
    public bool HeaderlessOutput { get; init; }

    /// <summary>Gets whether the border is the box format's: a rule after every row, the top rule even without headers, and each <c>│</c> in a value escaped as <c>\│</c>; it needs <see cref="BarredUnicode"/> too.</summary>
    internal bool Boxed { get; init; }
}
