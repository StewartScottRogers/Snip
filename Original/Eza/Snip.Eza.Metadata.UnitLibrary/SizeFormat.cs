namespace Snip.Eza.Metadata;

/// <summary>How eza writes a size: decimal prefixes (the default), binary prefixes (<c>-b</c>) or whole bytes (<c>-B</c>).</summary>
public enum SizeFormat
{
    /// <summary>Decimal prefixes, base 1000: <c>2.0k</c>.</summary>
    Decimal,

    /// <summary>Binary prefixes, base 1024: <c>2.0Ki</c>.</summary>
    Binary,

    /// <summary>Whole bytes with thousands separators: <c>2,000</c>.</summary>
    Bytes,
}
