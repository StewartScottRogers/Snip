namespace Snip.Eza.Options;

/// <summary>How an eza option's value is checked before it is accepted.</summary>
internal enum EzaValueCheck
{
    /// <summary>Any text is accepted (<c>--ignore-glob</c>).</summary>
    Text,

    /// <summary>One of a fixed list of values, compared case-sensitively.</summary>
    Choice,

    /// <summary>An unsigned 64-bit number, read as Rust reads one (<c>--level</c>, <c>--width</c>).</summary>
    Unsigned,

    /// <summary>A time style: one of eza's named styles or <c>+</c> and a custom format.</summary>
    TimeStyle,
}
