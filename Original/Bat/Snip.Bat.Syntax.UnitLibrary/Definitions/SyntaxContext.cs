namespace Snip.Bat.Syntax.Definitions;

/// <summary>One context of a syntax definition: its meta keys and its patterns in order.</summary>
/// <param name="MetaScope">Scopes over the whole context, the text that pushed it included (<c>meta_scope</c>).</param>
/// <param name="MetaContentScope">Scopes over the context's own text (<c>meta_content_scope</c>).</param>
/// <param name="MetaIncludePrototype">Whether the <c>prototype</c> context is included (<c>meta_include_prototype</c>, true by default).</param>
/// <param name="ClearScopes">How many scopes <c>clear_scopes</c> removes from the stack; 0 when it is absent.</param>
/// <param name="ClearsAllScopes">Whether <c>clear_scopes: true</c> removes every scope.</param>
/// <param name="Patterns">The <c>match</c> and <c>include</c> items in order.</param>
public sealed record SyntaxContext(
    IReadOnlyList<string> MetaScope,
    IReadOnlyList<string> MetaContentScope,
    bool MetaIncludePrototype,
    int ClearScopes,
    bool ClearsAllScopes,
    IReadOnlyList<ContextPattern> Patterns);
