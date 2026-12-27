namespace Snip.GoRegex;

/// <summary>The Go release an upstream was built with, which decides the Unicode script names its patterns may use.</summary>
public enum GoRegexVersion
{
    /// <summary>Go 1.26 (mlr 6.24.0): the scripts of Unicode 15, and none whose name has more than one word.</summary>
    Go126,

    /// <summary>Go 1.27 (gdu 6.0.0 and fzf 0.76.0): the scripts of Unicode 17.</summary>
    Go127,
}
