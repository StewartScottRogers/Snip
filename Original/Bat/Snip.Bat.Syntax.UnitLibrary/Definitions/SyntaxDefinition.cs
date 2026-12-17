namespace Snip.Bat.Syntax.Definitions;

/// <summary>A syntax definition read from a .sublime-syntax file, as syntect's loader models it.</summary>
/// <param name="Name">The syntax's name: its <c>name</c> key, or the fallback name when it has none.</param>
/// <param name="Scope">The scope every match in the syntax sits under (<c>scope</c>).</param>
/// <param name="FileExtensions">The file extensions and names the syntax claims (<c>file_extensions</c>, then <c>hidden_file_extensions</c>, as syntect appends them).</param>
/// <param name="FirstLineMatch">The pattern a file's first line is tried against (<c>first_line_match</c>), variables substituted.</param>
/// <param name="Hidden">Whether the syntax is left out of the language list (<c>hidden</c>).</param>
/// <param name="Variables">The <c>variables</c> as written, before substitution.</param>
/// <param name="Contexts">The <c>contexts</c> by name; <c>main</c> is always among them.</param>
public sealed record SyntaxDefinition(
    string Name,
    string Scope,
    IReadOnlyList<string> FileExtensions,
    SyntaxRegex? FirstLineMatch,
    bool Hidden,
    IReadOnlyDictionary<string, string> Variables,
    IReadOnlyDictionary<string, SyntaxContext> Contexts);
