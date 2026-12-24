using System.Text;

namespace Snip.RustRegex;

/// <summary>
/// A .NET regular expression being written from a regex crate pattern, with the index in the pattern
/// each of its characters came from, so an offset .NET reports can be mapped back into the pattern.
/// </summary>
public sealed class TranslationBuffer
{
    private readonly StringBuilder text = new();
    private readonly List<int> origins = [];

    /// <summary>The number of characters written.</summary>
    public int Length => text.Length;

    /// <summary>Writes <paramref name="value"/>, every character of it coming from <paramref name="origin"/>.</summary>
    public void Append(string value, int origin)
    {
        text.Append(value);
        origins.AddRange(Enumerable.Repeat(origin, value.Length));
    }

    /// <summary>Copies <paramref name="length"/> characters of <paramref name="pattern"/> from <paramref name="start"/> unchanged.</summary>
    public void AppendSource(string pattern, int start, int length)
    {
        text.Append(pattern, start, length);
        origins.AddRange(Enumerable.Range(start, length));
    }

    /// <summary>Writes everything <paramref name="other"/> holds.</summary>
    public void Append(TranslationBuffer other)
    {
        text.Append(other.text);
        origins.AddRange(other.origins);
    }

    /// <summary>Inserts <paramref name="value"/> before the character at <paramref name="position"/>, coming from where that character came from.</summary>
    public void Insert(int position, string value)
    {
        text.Insert(position, value);
        origins.InsertRange(position, Enumerable.Repeat(origins[position], value.Length));
    }

    /// <summary>Takes back everything after the first <paramref name="length"/> characters.</summary>
    /// <param name="length">How many characters stay.</param>
    public void Truncate(int length)
    {
        text.Length = length;
        origins.RemoveRange(length, origins.Count - length);
    }

    /// <summary>
    /// Maps an offset .NET reported into this expression back into the pattern: the index just past
    /// the pattern character the expression's character before the offset came from.
    /// </summary>
    /// <param name="offset">.NET's offset.</param>
    /// <param name="patternLength">The length of the pattern as given.</param>
    public int PatternOffset(int offset, int patternLength)
    {
        if (offset >= origins.Count)
        {
            return patternLength;
        }

        return offset <= 0 ? 0 : origins[offset - 1] + 1;
    }

    /// <summary>The expression written.</summary>
    public override string ToString() => text.ToString();
}
