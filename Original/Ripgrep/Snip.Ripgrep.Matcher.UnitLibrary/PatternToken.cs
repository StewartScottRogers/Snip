using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>A piece of an expression.</summary>
/// <param name="Text">How it is written.</param>
/// <param name="Atom">What it matches; null for what matches nothing by itself, such as a parenthesis, a repetition or a comment.</param>
/// <param name="Options">The options in force after it: ignoring case, <c>^</c> and <c>$</c> at each line, <c>.</c> matching a line feed, and white space passed over.</param>
internal readonly record struct PatternToken(string Text, PatternAtom? Atom, RegexOptions Options);
