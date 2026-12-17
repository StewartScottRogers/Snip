namespace Snip.Bat.Syntax.Definitions;

/// <summary>A context of the same syntax, by name.</summary>
/// <param name="Name">The context's name.</param>
public sealed record NamedContextReference(string Name) : ContextReference;
