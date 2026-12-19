namespace Snip.Fzf.Terminal.Output;

/// <summary>Where the frame writer leaves the terminal's cursor after a frame, such as the end of fzf's query.</summary>
/// <param name="Row">The frame row, from zero.</param>
/// <param name="Column">The frame column, from zero.</param>
public readonly record struct FrameCursor(int Row, int Column);
