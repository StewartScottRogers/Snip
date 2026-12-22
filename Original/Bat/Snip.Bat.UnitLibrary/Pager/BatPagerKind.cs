namespace Snip.Bat.Pager;

/// <summary>The pagers bat treats specially (its <c>PagerKind</c>, src/pager.rs).</summary>
internal enum BatPagerKind
{
    /// <summary>A pager bat knows nothing about.</summary>
    Other,

    /// <summary>bat itself, or snip: refused, because it would start itself for ever.</summary>
    Bat,

    /// <summary>less.</summary>
    Less,

    /// <summary>more or most, which show no colours.</summary>
    WithoutColour,

    /// <summary>The pager inside bat (<c>--pager=builtin</c>).</summary>
    Builtin,
}
