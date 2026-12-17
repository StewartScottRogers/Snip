namespace Snip.Fd.Exec;

/// <summary>One piece of a command argument: literal text, or a placeholder.</summary>
/// <param name="Text">The literal text; empty for a placeholder.</param>
/// <param name="Placeholder">The placeholder, or <see langword="null"/> for literal text.</param>
public sealed record FdTemplateSegment(string Text, FdPlaceholder? Placeholder);
