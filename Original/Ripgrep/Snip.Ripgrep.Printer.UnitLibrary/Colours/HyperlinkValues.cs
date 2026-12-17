namespace Snip.Ripgrep.Printer.Colours;

/// <summary>What fills a <see cref="HyperlinkFormat"/>'s variables for one printed path.</summary>
/// <param name="EncodedPath">The path as <see cref="HyperlinkPath.Encode"/> gives it.</param>
/// <param name="Line">The line number, or <see langword="null"/> when there is none (rg then writes 1).</param>
/// <param name="Column">The column number, or <see langword="null"/> when there is none (rg then writes 1).</param>
/// <param name="Host">The hostname <see cref="HyperlinkEnvironment.Host"/> gives.</param>
/// <param name="WslPrefix">The prefix <see cref="HyperlinkEnvironment.WslPrefix"/> gives.</param>
public sealed record HyperlinkValues(byte[] EncodedPath, ulong? Line, ulong? Column, string Host, string WslPrefix);
