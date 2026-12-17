namespace Snip.Csvkit.Csvclean;

/// <summary><c>RowChecker</c>'s keyword arguments (<c>csvkit/cleanup.py</c> lines 37-51).</summary>
public sealed record RowCheckerOptions
{
    /// <summary>Gets a value indicating whether rows shorter or longer than the header are reported (<c>length_mismatch</c>).</summary>
    public bool LengthMismatch { get; init; }

    /// <summary>Gets a value indicating whether columns empty in every data row are reported (<c>empty_columns</c>).</summary>
    public bool EmptyColumns { get; init; }

    /// <summary>Gets a value indicating whether the header's whitespace is collapsed (<c>header_normalize_space</c>).</summary>
    public bool HeaderNormalizeSpace { get; init; }

    /// <summary>Gets a value indicating whether consecutive short rows are merged into one (<c>join_short_rows</c>).</summary>
    public bool JoinShortRows { get; init; }

    /// <summary>Gets the text that joins the edge cells of merged rows (<c>separator</c>).</summary>
    public string Separator { get; init; } = "\n";

    /// <summary>Gets a value indicating whether short rows are padded to the header's length (<c>fill_short_rows</c>).</summary>
    public bool FillShortRows { get; init; }

    /// <summary>Gets the padding cell (<c>fillvalue</c>); <see langword="null"/> is Python's <c>None</c>, written as an empty field.</summary>
    public string? FillValue { get; init; }

    /// <summary>Gets a value indicating whether column numbers in messages start at 0 (<c>zero_based</c>).</summary>
    public bool ZeroBased { get; init; }

    /// <summary>Gets a value indicating whether rows of the wrong length are left out of the output (<c>omit_error_rows</c>).</summary>
    public bool OmitErrorRows { get; init; }
}
