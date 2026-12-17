namespace Snip.Ripgrep.Matcher;

/// <summary>Where one match lies in the text searched, in UTF-16 code units.</summary>
/// <param name="Index">The match's first character.</param>
/// <param name="Length">The match's length; zero for an empty match.</param>
public readonly record struct MatchSpan(int Index, int Length);
