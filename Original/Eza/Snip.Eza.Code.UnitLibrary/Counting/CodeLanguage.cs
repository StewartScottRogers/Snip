namespace Snip.Eza.Code.Counting;

/// <summary>A language eza counts lines of.</summary>
/// <param name="Name">The name eza prints.</param>
/// <param name="Comments">The comments it recognises.</param>
internal sealed record CodeLanguage(string Name, CommentSyntax Comments);
