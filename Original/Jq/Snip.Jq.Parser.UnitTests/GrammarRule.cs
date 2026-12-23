namespace Snip.Jq.Parser.UnitTests;

/// <summary>
/// One rule of a <see cref="Grammar"/>.
/// </summary>
/// <param name="Left">The nonterminal the rule builds.</param>
/// <param name="Right">The symbols it is built from.</param>
/// <param name="Precedence">The precedence of its <c>%prec</c> token, else of its last terminal, if any.</param>
internal sealed record GrammarRule(int Left, int[] Right, GrammarPrecedence? Precedence);
