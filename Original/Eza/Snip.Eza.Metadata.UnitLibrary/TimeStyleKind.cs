namespace Snip.Eza.Metadata;

/// <summary>The styles eza's <c>--time-style</c> accepts.</summary>
public enum TimeStyleKind
{
    /// <summary><c>default</c>: <c>17 Dec 04:50</c> this year, <c> 5 Mar  2025</c> otherwise.</summary>
    Default,

    /// <summary><c>iso</c>: <c>12-17 04:50</c> this year, <c>2025-03-05</c> otherwise.</summary>
    Iso,

    /// <summary><c>long-iso</c>: <c>2026-12-17 04:50</c>.</summary>
    LongIso,

    /// <summary><c>full-iso</c>: <c>2026-12-17 04:50:40.856732900 -0700</c>.</summary>
    FullIso,

    /// <summary><c>relative</c>: <c>3 hours</c>, <c>1 year</c>, <c>now</c>.</summary>
    Relative,

    /// <summary><c>+FORMAT</c>: a strftime format, or two separated by a newline (other years, then this year).</summary>
    Custom,
}
