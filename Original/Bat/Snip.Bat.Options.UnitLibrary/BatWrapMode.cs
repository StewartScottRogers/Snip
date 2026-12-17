namespace Snip.Bat.Options;

/// <summary>bat's text-wrapping mode, the value of --wrap.</summary>
public enum BatWrapMode
{
    /// <summary>Wrap when decorations are on (the default).</summary>
    Auto,
    /// <summary>Do not wrap.</summary>
    Never,
    /// <summary>Wrap at any character.</summary>
    Character,
    /// <summary>Wrap at word boundaries.</summary>
    Word,
}
