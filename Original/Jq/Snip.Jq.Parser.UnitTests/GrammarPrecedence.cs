namespace Snip.Jq.Parser.UnitTests;

/// <summary>
/// The precedence of a terminal or a rule.
/// </summary>
/// <param name="Level">How tightly it binds: a higher level binds tighter.</param>
/// <param name="Associativity"><c>left</c>, <c>right</c>, <c>nonassoc</c>, or <c>precedence</c> for none.</param>
internal sealed record GrammarPrecedence(int Level, string Associativity);
