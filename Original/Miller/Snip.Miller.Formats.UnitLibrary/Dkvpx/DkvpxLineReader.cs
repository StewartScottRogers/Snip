using System.Text;
using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Dkvpx;

/// <summary>
/// Reads an input's lines, each with its line feed if it has one. A carriage return before the line feed, or at the very
/// end of the input, is dropped, and so is a byte order mark at the start of the input.
/// </summary>
/// <param name="input">The input.</param>
/// <param name="longestText">The most characters a line may hold.</param>
internal sealed class DkvpxLineReader(TextReader input, int longestText)
{
    private readonly StringBuilder line = new();
    private bool atStart = true;

    /// <summary>Reads the next line. An input that fails as it is read, as damaged compressed data does, ends there.</summary>
    /// <returns>The line, or <see langword="null"/> at the end of the input.</returns>
    /// <exception cref="MillerFormatException">The line is too long.</exception>
    public string? ReadLine()
    {
        this.line.Clear();
        int next;
        while ((next = this.ReadCharacter()) != -1)
        {
            RecordTextLimit.CheckRoom(this.line, 1, longestText).Append((char)next);
            if (next == '\n')
            {
                break;
            }
        }

        this.DropByteOrderMark();
        if (this.line.Length == 0)
        {
            return null;
        }

        this.DropCarriageReturn();
        return this.line.ToString();
    }

    private int ReadCharacter()
    {
        try
        {
            return input.Read();
        }
        catch (IOException)
        {
            return -1;
        }
    }

    private void DropByteOrderMark()
    {
        if (this.atStart && this.line.Length > 0 && this.line[0] == '\uFEFF')
        {
            this.line.Remove(0, 1);
        }

        this.atStart = false;
    }

    private void DropCarriageReturn()
    {
        int length = this.line.Length;
        if (this.line[length - 1] == '\r')
        {
            this.line.Length = length - 1;
        }
        else if (length >= 2 && this.line[length - 1] == '\n' && this.line[length - 2] == '\r')
        {
            this.line.Remove(length - 2, 1);
        }
    }
}
