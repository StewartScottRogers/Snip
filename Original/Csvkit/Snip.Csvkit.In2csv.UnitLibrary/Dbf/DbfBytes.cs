using System.Globalization;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.In2csv.Dbf;

/// <summary>A file's bytes read as a Python binary file is: <c>read(n)</c> returns fewer bytes at the end, <c>seek</c> may pass it.</summary>
/// <param name="bytes">The file's bytes.</param>
internal sealed class DbfBytes(byte[] bytes)
{
    /// <summary>Gets or sets the position (<c>tell</c> and <c>seek</c>), never negative.</summary>
    public long Position { get; set; }

    /// <summary><c>read(count)</c>: up to <paramref name="count"/> bytes from the position.</summary>
    /// <param name="count">The bytes wanted, not negative.</param>
    /// <returns>The bytes read, fewer at the end of the file.</returns>
    public byte[] Read(long count)
    {
        long start = Math.Min(Position, bytes.LongLength);
        long end = Math.Min(bytes.LongLength, start + count);
        Position += count;
        return bytes[(int)start..(int)end];
    }

    /// <summary><c>struct.unpack</c>'s check that the buffer is the format's size.</summary>
    /// <param name="data">The bytes read.</param>
    /// <param name="size">The format's size.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="PythonException"><c>struct.error</c> when they are fewer.</exception>
    public static byte[] Exactly(byte[] data, int size) => data.Length == size
        ? data
        : throw new PythonException("struct.error", string.Create(CultureInfo.InvariantCulture, $"unpack requires a buffer of {size} bytes"));
}
