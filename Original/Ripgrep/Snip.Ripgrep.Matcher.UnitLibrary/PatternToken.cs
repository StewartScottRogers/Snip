namespace Snip.Ripgrep.Matcher;

/// <summary>A piece of an expression.</summary>
/// <param name="Text">How it is written.</param>
/// <param name="Atom">What it matches; null for what matches nothing by itself, such as a parenthesis, a repetition or a comment.</param>
internal readonly record struct PatternToken(string Text, PatternAtom? Atom);
