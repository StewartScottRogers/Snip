namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>A message ripgrep prints only under <c>--debug</c>, about a decompression program it cannot use.</summary>
/// <param name="SourceLine">The line of ripgrep's <c>crates/cli/src/decompress.rs</c> that prints it, which is part of the message.</param>
/// <param name="Text">The message.</param>
public sealed record PreprocessingDebugMessage(int SourceLine, string Text);
