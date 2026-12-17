namespace Snip.Eza.Render.Names;

/// <summary>When eza shows a name decoration: the WHEN value of <c>--icons</c>, <c>-F</c>/<c>--classify</c> and <c>--hyperlink</c>.</summary>
public enum DisplayWhen
{
    /// <summary>Only when standard output is a terminal (<c>auto</c>, and the option given without a value).</summary>
    Auto,

    /// <summary>Always (<c>always</c>).</summary>
    Always,

    /// <summary>Never (<c>never</c>, and the option absent).</summary>
    Never,
}
