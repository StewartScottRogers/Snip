// Ported to C# from scannerc.go and yamlprivateh.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
using System.Text;

namespace Snip.Miller.Yaml.Scanning;

/// <summary>UTF-8 text built up a character at a time.</summary>
/// <param name="longestLength">The most bytes it holds.</param>
internal sealed class YamlTextBuilder(int longestLength = YamlTextBuilder.LongestString)
{
    /// <summary>The most characters a .NET string holds.</summary>
    private const int LongestString = 0x3FFFFFDF;

    private byte[] bytes = [];

    /// <summary>Gets the length in bytes.</summary>
    public int Length { get; private set; }

    /// <summary>Gets a value indicating whether the text starts with a line feed.</summary>
    public bool StartsWithLineFeed => this.Length > 0 && this.bytes[0] == '\n';

    /// <summary>Adds one byte.</summary>
    /// <exception cref="YamlException">The text is full. The library has no such limit.</exception>
    public void Append(byte value)
    {
        if (this.Length == this.bytes.Length)
        {
            this.Grow();
        }

        this.bytes[this.Length++] = value;
    }

    /// <summary>Adds bytes.</summary>
    public void Append(ReadOnlySpan<byte> values)
    {
        foreach (byte value in values)
        {
            this.Append(value);
        }
    }

    /// <summary>Moves the text of another builder to the end of this one, and leaves the other empty.</summary>
    public void TakeFrom(YamlTextBuilder other)
    {
        this.Append(other.bytes.AsSpan(0, other.Length));
        other.Clear();
    }

    /// <summary>Makes the text empty.</summary>
    public void Clear() => this.Length = 0;

    /// <inheritdoc/>
    public override string ToString() => Encoding.UTF8.GetString(this.bytes, 0, this.Length);

    private void Grow()
    {
        if (this.Length == longestLength)
        {
            throw YamlException.WithoutLine($"the input holds a text of more than {longestLength} bytes, which is too long");
        }

        Array.Resize(ref this.bytes, (int)Math.Min(Math.Max(32, this.Length * 2L), longestLength));
    }
}
