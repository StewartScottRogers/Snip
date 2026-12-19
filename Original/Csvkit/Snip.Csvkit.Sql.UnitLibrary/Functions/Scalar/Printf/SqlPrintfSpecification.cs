namespace Snip.Csvkit.Sql.Functions.Scalar.Printf;

/// <summary>One <c>%</c> conversion of a format (<c>printf.html</c>): its flags, width, precision and conversion character.</summary>
internal sealed class SqlPrintfSpecification
{
    /// <summary>A <c>%</c> that ends the format, written as itself.</summary>
    internal static SqlPrintfSpecification LoneTrailingPercent => new() { Conversion = '%' };

    /// <summary>The <c>-</c> flag, or a negative <c>*</c> width: pad on the right.</summary>
    internal bool LeftAlign { get; set; }

    /// <summary>The <c>0</c> flag: pad a number with leading zeros.</summary>
    internal bool ZeroPad { get; set; }

    /// <summary>The <c>#</c> flag: the alternate form (a <c>0x</c> prefix, a point that stays).</summary>
    internal bool Alternate { get; set; }

    /// <summary>The <c>!</c> flag: more digits and trailing zeros dropped for a REAL; characters, not bytes, for text.</summary>
    internal bool AlternateForm2 { get; set; }

    /// <summary>The <c>,</c> flag: commas between thousands.</summary>
    internal bool Thousands { get; set; }

    /// <summary>What goes before a positive number: empty, <c>+</c> or a space, whichever flag came last.</summary>
    internal string SignPrefix { get; set; } = string.Empty;

    /// <summary>The least width, 0 for none.</summary>
    internal int Width { get; set; }

    /// <summary>The precision, or <see langword="null"/> for none.</summary>
    internal int? Precision { get; set; }

    /// <summary>The conversion character, such as <c>d</c> or <c>s</c>.</summary>
    internal char Conversion { get; set; }
}
