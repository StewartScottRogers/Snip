using Snip.Fzf.Render.Preview;

namespace Snip.Fzf.Finder.Preview;

/// <summary>The lines a preview command has printed since it last cleared the screen. <see cref="Shown"/> keeps what it gave when more lines come.</summary>
/// <param name="tabstop">The columns between tab stops.</param>
internal sealed class FzfPreviewLines(int tabstop)
{
    /// <summary>fzf's <c>clearCode</c>: a command that prints it, as <c>watch</c> does, starts its preview afresh.</summary>
    private const string ClearScreen = "\u001b[2J";

    private string[] lines = new string[16];
    private int count;

    /// <summary>Gets the lines so far.</summary>
    public ArraySegment<string> Shown => new(lines, 0, count);

    /// <summary>Adds a line, or what follows its first clear-screen sequence to an empty preview.</summary>
    /// <param name="line">The line as the command printed it.</param>
    /// <returns>Whether the line cleared the lines before it.</returns>
    public bool Add(string line)
    {
        int clear = line.IndexOf(ClearScreen, StringComparison.Ordinal);
        if (clear >= 0)
        {
            lines = new string[16];
            count = 0;
            line = line[(clear + ClearScreen.Length)..];
        }

        foreach (string row in FzfPreviewIndexControl.Split(line, tabstop))
        {
            if (count == lines.Length)
            {
                Array.Resize(ref lines, count * 2);
            }

            lines[count++] = row;
        }

        return clear >= 0;
    }
}
