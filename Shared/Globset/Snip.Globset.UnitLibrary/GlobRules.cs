namespace Snip.Globset;

/// <summary>Which upstream releases' globs to follow where the pinned ones differ.</summary>
public enum GlobRules
{
    /// <summary>
    /// The rules of fd 10.5.2, bat 0.27.0 and ripgrep up to 15.1.0: a <c>[...]</c> class can match <c>/</c>, and
    /// <c>{...}</c> groups may nest more than 100 deep.
    /// </summary>
    BeforeRipgrep16,

    /// <summary>
    /// The rules of ripgrep 16.0.0: a class never matches <c>/</c> when <see cref="GlobOptions.LiteralSeparator"/> is
    /// on, and more than 100 nested <c>{...}</c> groups are a <see cref="GlobSyntaxError.AlternatesNestedTooDeeply"/> error.
    /// </summary>
    Ripgrep16,
}
