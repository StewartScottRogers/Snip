namespace Snip.RustRegex;

/// <summary>The Rust regex crate's reason for refusing a pattern and the span its caret marks.</summary>
/// <param name="Reason">The regex crate's reason, such as <c>unclosed group</c>.</param>
/// <param name="Start">Where the span starts in the pattern.</param>
/// <param name="Length">How many characters the span covers.</param>
public readonly record struct RegexFault(string Reason, int Start, int Length);
