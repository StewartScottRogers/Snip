namespace Snip.Miller.Formats.Abstractions;

/// <summary>
/// The part of an input that is held while it is split at a separator: the record being read and what was read after it. It
/// grows only when that record fills it, and no character is searched or moved again for every block read.
/// </summary>
/// <param name="input">The input.</param>
/// <param name="separator">The separator, which is not empty.</param>
/// <param name="longestText">The most characters a record may hold.</param>
internal sealed class RecordTextWindow(TextReader input, string separator, int longestText)
{
    private const int InitialLength = 65536;

    private char[] window = new char[Math.Min(InitialLength, longestText)];
    private int start;
    private int searched;
    private int end;

    /// <summary>Reads up to the next separator.</summary>
    /// <returns>The text before it, or <see langword="null"/> when no separator is left.</returns>
    /// <exception cref="MillerFormatException">The record is too long.</exception>
    public string? ReadToSeparator()
    {
        int at;
        while ((at = this.window.AsSpan(this.searched, this.end - this.searched).IndexOf(separator)) < 0)
        {
            this.searched = Math.Max(this.start, this.end - separator.Length + 1);
            if (!this.ReadMore())
            {
                return null;
            }
        }

        string record = new(this.window, this.start, this.searched + at - this.start);
        this.start = this.searched + at + separator.Length;
        this.searched = this.start;
        return record;
    }

    /// <summary>Gives the text after the last separator, once no separator is left.</summary>
    /// <returns>The text, which is empty when the input ended because reading it failed, as mlr drops it then.</returns>
    public string Rest() => new(this.window, this.start, this.end - this.start);

    private bool ReadMore()
    {
        this.MakeRoom();
        try
        {
            int read = input.Read(this.window, this.end, this.window.Length - this.end);
            this.end += read;
            return read > 0;
        }
        catch (IOException)
        {
            this.end = this.start;
            return false;
        }
    }

    private void MakeRoom()
    {
        if (this.end < this.window.Length)
        {
            return;
        }

        int held = this.end - this.start;
        char[] source = this.window;
        if (held == source.Length)
        {
            this.window = held < longestText ? new char[Math.Min(2L * held, longestText)] : throw RecordTextLimit.TooLong(longestText);
        }

        Array.Copy(source, this.start, this.window, 0, held);
        this.searched -= this.start;
        this.start = 0;
        this.end = held;
    }
}
