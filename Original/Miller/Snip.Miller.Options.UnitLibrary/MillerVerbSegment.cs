namespace Snip.Miller.Options;

/// <summary>One verb of the <c>then</c> chain, with its arguments kept raw for the verb to parse.</summary>
/// <param name="Name">The verb's name, such as <c>head</c>.</param>
/// <param name="Arguments">The verb's arguments, after its name and before the next <c>then</c>.</param>
public sealed record MillerVerbSegment(string Name, IReadOnlyList<string> Arguments);
