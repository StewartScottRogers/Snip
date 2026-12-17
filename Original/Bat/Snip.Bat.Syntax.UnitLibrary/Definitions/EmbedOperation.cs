namespace Snip.Bat.Syntax.Definitions;

/// <summary><c>embed</c>: another context runs until the <c>escape</c> pattern matches.</summary>
/// <param name="Context">The context embedded.</param>
/// <param name="EmbedScope">The scopes over the embedded text (<c>embed_scope</c>).</param>
/// <param name="Escape">The pattern that ends the embedded text (<c>escape</c>), variables substituted.</param>
/// <param name="EscapeCaptures">The scopes given to the escape's capture groups (<c>escape_captures</c>).</param>
public sealed record EmbedOperation(
    ContextReference Context,
    IReadOnlyList<string> EmbedScope,
    SyntaxRegex Escape,
    IReadOnlyDictionary<int, IReadOnlyList<string>> EscapeCaptures) : MatchOperation;
