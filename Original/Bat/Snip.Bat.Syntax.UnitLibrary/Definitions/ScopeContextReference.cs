namespace Snip.Bat.Syntax.Definitions;

/// <summary>A context of another syntax found by its scope (<c>scope:source.c</c> or <c>scope:source.c#strings</c>).</summary>
/// <param name="Scope">The other syntax's scope.</param>
/// <param name="SubContext">The context after <c>#</c>, or <see langword="null"/> for its <c>main</c>.</param>
public sealed record ScopeContextReference(string Scope, string? SubContext) : ContextReference;
