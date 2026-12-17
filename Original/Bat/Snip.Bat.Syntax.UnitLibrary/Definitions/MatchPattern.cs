namespace Snip.Bat.Syntax.Definitions;

/// <summary>A <c>match</c> item: a pattern, the scopes it gives the text it matches, and what it does to the context stack.</summary>
/// <param name="Regex">The <c>match</c> pattern, variables substituted.</param>
/// <param name="Scope">The scopes given to the whole match (<c>scope</c>).</param>
/// <param name="Captures">The scopes given to each capture group by number (<c>captures</c>).</param>
/// <param name="Operation">The <c>push</c>, <c>set</c>, <c>pop</c> or <c>embed</c>, or <see langword="null"/> when there is none.</param>
/// <param name="WithPrototype">The patterns <c>with_prototype</c> adds to every context pushed, or <see langword="null"/>.</param>
/// <param name="Line">The one-based line the item starts on.</param>
public sealed record MatchPattern(
    SyntaxRegex Regex,
    IReadOnlyList<string> Scope,
    IReadOnlyDictionary<int, IReadOnlyList<string>> Captures,
    MatchOperation? Operation,
    SyntaxContext? WithPrototype,
    int Line) : ContextPattern(Line);
