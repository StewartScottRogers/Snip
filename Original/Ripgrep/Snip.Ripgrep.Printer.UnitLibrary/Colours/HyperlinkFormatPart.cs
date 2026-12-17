namespace Snip.Ripgrep.Printer.Colours;

/// <summary>One part of a <see cref="HyperlinkFormat"/>: literal text, or a variable.</summary>
/// <param name="Text">The literal text, empty for a variable.</param>
/// <param name="Variable">The variable, or <see langword="null"/> for literal text.</param>
public sealed record HyperlinkFormatPart(string Text, HyperlinkVariable? Variable);
