namespace Snip.Bat.Decorations.Style;

/// <summary>
/// The command line and environment settings that decide bat's style components.
/// </summary>
/// <param name="StyleLists">Each comma-separated style list in the order bat reads them: <c>BAT_STYLE</c> first, then every <c>--style</c> value.</param>
/// <param name="DecorationsNever">Whether <c>--decorations=never</c> was given.</param>
/// <param name="NumberOnly">Whether <c>-n</c> (<c>--number</c>) or <c>-b</c> (<c>--number-nonblank</c>) was given.</param>
/// <param name="PlainCount">How many times <c>-p</c> (<c>--plain</c>) was given.</param>
/// <param name="OutputIsTerminal">Whether standard output is a terminal, which <c>auto</c> and a first list of only <c>+name</c> and <c>-name</c> depend on.</param>
public sealed record StyleRequest(IReadOnlyList<string> StyleLists, bool DecorationsNever, bool NumberOnly, int PlainCount, bool OutputIsTerminal);
