namespace Snip.Bat.Syntax.Highlighting;

/// <summary>A match's stack operation with its context references resolved; a reference that does not resolve is <see langword="null"/>.</summary>
/// <param name="Kind">What the match does to the stack.</param>
/// <param name="PopCount">How many contexts a pop removes.</param>
/// <param name="Contexts">The contexts a push or set puts on the stack, bottom first.</param>
internal sealed record LinkedOperation(LinkedOperationKind Kind, int PopCount, IReadOnlyList<LinkedContext?> Contexts)
{
    /// <summary>The operation of a match that leaves the stack as it is.</summary>
    public static LinkedOperation None { get; } = new(LinkedOperationKind.None, 0, []);

    /// <summary>The operation that pops one context.</summary>
    public static LinkedOperation PopOne { get; } = new(LinkedOperationKind.Pop, 1, []);

    /// <summary>Returns the contexts, throwing when one does not resolve.</summary>
    /// <returns>The resolved contexts.</returns>
    public IReadOnlyList<LinkedContext> RequireContexts()
        => [.. Contexts.Select(context => context ?? throw new SyntaxHighlightingException("a context the definition pushes or sets does not exist"))];
}
