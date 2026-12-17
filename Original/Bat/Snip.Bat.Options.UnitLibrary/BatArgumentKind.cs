namespace Snip.Bat.Options;

/// <summary>How a clap argument of bat takes values.</summary>
internal enum BatArgumentKind
{
    /// <summary>A flag that takes no value.</summary>
    Flag,

    /// <summary>A flag that counts its occurrences (-p, -pp).</summary>
    Count,

    /// <summary>An option with one value; a later occurrence replaces it.</summary>
    Value,

    /// <summary>An option whose values from every occurrence are kept, in order.</summary>
    Append,
}
