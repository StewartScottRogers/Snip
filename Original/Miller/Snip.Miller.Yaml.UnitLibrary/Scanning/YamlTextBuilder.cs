// Ported to C# from scannerc.go and yamlprivateh.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
using System.Text;

namespace Snip.Miller.Yaml.Scanning;

/// <summary>UTF-8 text built up a character at a time.</summary>
internal sealed class YamlTextBuilder
{
    private byte[] bytes = [];

    /// <summary>Gets the length in bytes.</summary>
    public int Length { get; private set; }

    /// <summary>Gets a value indicating whether the text starts with a line feed.</summary>
    public bool StartsWithLineFeed => this.Length > 0 && this.bytes[0] == '\n';

    /// <summary>Adds one byte.</summary>
    public void Append(byte value)
    {
        if (this.Length == this.bytes.Length)
        {
            Array.Resize(ref this.bytes, Math.Max(32, this.Length * 2));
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
}
