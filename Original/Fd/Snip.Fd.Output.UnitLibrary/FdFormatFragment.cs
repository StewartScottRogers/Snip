namespace Snip.Fd.Output;

/// <summary>One fragment of a parsed <c>--format</c> template.</summary>
/// <param name="Token">What the fragment prints.</param>
/// <param name="Text">The literal text when <paramref name="Token"/> is <see cref="FdFormatToken.Text"/>; empty otherwise.</param>
public sealed record FdFormatFragment(FdFormatToken Token, string Text);
