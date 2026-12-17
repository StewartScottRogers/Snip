namespace Snip.Bat.Paging.Content;

/// <summary>
/// One stretch of a line as bat 0.27.0's escape sequence scanner splits it: plain text or one escape sequence.
/// </summary>
/// <param name="Start">The index of the stretch's first character.</param>
/// <param name="End">The index just past the stretch's last character.</param>
/// <param name="IsText">Whether the stretch is plain text rather than an escape sequence.</param>
public readonly record struct EscapeSequenceSegment(int Start, int End, bool IsText);
