namespace Snip.Bat.Syntax.Highlighting;

/// <summary>A context with its references resolved and its prototype attached, as syntect's linked <c>Context</c>.</summary>
/// <param name="metaScope">The scopes given to the context's whole extent.</param>
/// <param name="metaContentScope">The scopes given to the text after the match that pushed it.</param>
/// <param name="clear">The clear applied when it is pushed, or <see langword="null"/> when it clears nothing.</param>
internal sealed class LinkedContext(IReadOnlyList<string> metaScope, IReadOnlyList<string> metaContentScope, ClearScopesOperation? clear) : ILinkedContextEntry
{
    private IReadOnlyList<LinkedPattern>? matchPatterns;

    /// <summary>Gets the scopes given to the context's whole extent.</summary>
    public IReadOnlyList<string> MetaScope { get; } = metaScope;

    /// <summary>Gets the scopes given to the text after the match that pushed it.</summary>
    public IReadOnlyList<string> MetaContentScope { get; } = metaContentScope;

    /// <summary>Gets the clear applied when the context is pushed, or <see langword="null"/>.</summary>
    public ClearScopesOperation? Clear { get; } = clear;

    /// <summary>Gets or sets the syntax's prototype when this context includes it.</summary>
    public LinkedContext? Prototype { get; set; }

    /// <summary>Gets the context's patterns and included contexts, in order.</summary>
    public List<ILinkedContextEntry> Entries { get; } = [];

    /// <summary>Gets a value indicating whether one of the context's patterns, included ones too, refers back to the captures of the match that pushed it.</summary>
    public bool UsesBackreferences => MatchPatterns.Any(pattern => pattern.HasBackreferences);

    /// <summary>Gets the context's match patterns in order, with included contexts' patterns in their place. They are collected
    /// the first time they are read, once every context is linked.</summary>
    public IReadOnlyList<LinkedPattern> MatchPatterns => matchPatterns ??= [.. Entries.SelectMany(entry => entry is LinkedPattern pattern ? [pattern] : ((LinkedContext)entry).MatchPatterns)];
}
