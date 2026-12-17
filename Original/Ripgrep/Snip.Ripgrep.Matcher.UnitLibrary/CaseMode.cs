namespace Snip.Ripgrep.Matcher;

/// <summary>How ripgrep's matcher treats letter case: <c>-s</c>, <c>-i</c> or <c>-S</c>.</summary>
public enum CaseMode
{
    /// <summary><c>-s</c>, <c>--case-sensitive</c>: case matters (ripgrep's default).</summary>
    Sensitive,

    /// <summary><c>-i</c>, <c>--ignore-case</c>: case never matters.</summary>
    Insensitive,

    /// <summary><c>-S</c>, <c>--smart-case</c>: case matters only when a pattern has an uppercase literal.</summary>
    Smart,
}
