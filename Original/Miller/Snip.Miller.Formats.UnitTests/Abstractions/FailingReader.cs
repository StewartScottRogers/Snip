namespace Snip.Miller.Formats.Abstractions;

/// <summary>Gives a text and then fails, as reading compressed data that is damaged after it does.</summary>
internal sealed class FailingReader(string text) : TextReader
{
    private int position;

    public override int Peek() => this.position < text.Length ? text[this.position] : throw new IOException("gzip: invalid checksum");

    public override int Read()
    {
        int next = this.Peek();
        this.position++;
        return next;
    }

    public override int Read(char[] buffer, int index, int count)
    {
        buffer[index] = (char)this.Read();
        return 1;
    }
}
