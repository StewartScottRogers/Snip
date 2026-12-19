namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>What bat knows about one input when it chooses its syntax.</summary>
/// <param name="Language">The <c>--language</c> (<c>-l</c>) value, or <see langword="null"/> when not given.</param>
/// <param name="FallbackSyntax">The <c>--fallback-syntax</c> value, or <see langword="null"/> when not given.</param>
/// <param name="Path">The input's path made absolute, as bat's PathAbs makes it (or the <c>--file-name</c> given for
/// it); <see langword="null"/> for standard input with no file name.</param>
/// <param name="ResolvedPath">The path with its links resolved (Rust's <c>fs::canonicalize</c>), tried when
/// <paramref name="Path"/> selects nothing; <see langword="null"/> when it cannot be resolved.</param>
/// <param name="FirstLine">The input's first line with its line ending, or <see langword="null"/> when it is not valid UTF-8.</param>
public sealed record SyntaxSelectionRequest(string? Language, string? FallbackSyntax, string? Path, string? ResolvedPath, string? FirstLine);
