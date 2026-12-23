namespace Snip.Eza.Code.Counting;

/// <summary>What starts and ends a comment in one language.</summary>
/// <param name="LineTokens">Each text that starts a comment running to the end of its line.</param>
/// <param name="Blocks">Each pair of texts that open and close a comment, which may span lines.</param>
internal sealed record CommentSyntax(IReadOnlyList<string> LineTokens, IReadOnlyList<(string Open, string Close)> Blocks);
