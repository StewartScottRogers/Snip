namespace Snip.Bat.Syntax.Highlighting;

/// <summary>A run of a line's text and the scopes in effect over all of it.</summary>
/// <param name="Text">The text.</param>
/// <param name="Scopes">The scopes in effect, outermost first.</param>
public sealed record ScopedText(string Text, IReadOnlyList<string> Scopes)
{
    /// <summary>Returns the text and its scopes, as <c>text=scope scope</c>.</summary>
    /// <returns>The text, an equals sign and the scopes separated by spaces.</returns>
    public override string ToString() => $"{Text}={string.Join(' ', Scopes)}";
}
