namespace Snip.Bat.Syntax.Definitions;

/// <summary>A context of another syntax found by its file (<c>Packages/C/C.sublime-syntax</c>, optionally <c>#context</c>).</summary>
/// <param name="Name">The file's name without its folder and <c>.sublime-syntax</c> extension.</param>
/// <param name="SubContext">The context after <c>#</c>, or <see langword="null"/> for its <c>main</c>.</param>
public sealed record FileContextReference(string Name, string? SubContext) : ContextReference;
