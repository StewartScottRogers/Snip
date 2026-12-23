namespace Snip.Bat.Syntax.Definitions;

/// <summary><c>pop</c>: one context comes off the top of the stack. syntect 5.3 pops one whatever the value: it does not know Sublime Text 4's counts, and reads <c>pop: false</c> as a pop too.</summary>
public sealed record PopOperation : MatchOperation;
