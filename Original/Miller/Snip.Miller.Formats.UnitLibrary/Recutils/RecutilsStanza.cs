namespace Snip.Miller.Formats.Recutils;

/// <summary>The lines of one recutils record, between empty lines.</summary>
/// <param name="CommentLines">The comment lines to pass to the output, which go out before the record.</param>
/// <param name="DataLines">The other lines; none when only comments follow the last record.</param>
internal sealed record RecutilsStanza(IReadOnlyList<string> CommentLines, IReadOnlyList<string> DataLines);
