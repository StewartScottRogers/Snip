namespace Snip.Globset;

/// <summary>Why a glob could not be parsed.</summary>
public enum GlobSyntaxError
{
    /// <summary>A <c>[</c> has no closing <c>]</c>.</summary>
    UnclosedClass,

    /// <summary>A range in a <c>[...]</c> class starts after it ends, such as <c>[z-a]</c>.</summary>
    InvalidRange,

    /// <summary>A <c>}</c> has no opening <c>{</c>.</summary>
    UnopenedAlternates,

    /// <summary>A <c>{</c> has no closing <c>}</c>.</summary>
    UnclosedAlternates,

    /// <summary>The glob ends with a backslash that escapes nothing.</summary>
    DanglingEscape,

    /// <summary>More than 100 <c>{</c> groups are open at once, which <see cref="GlobRules.Ripgrep16"/> refuses.</summary>
    AlternatesNestedTooDeeply,
}
