using System.IO.Compression;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.In2csv.Excel;

/// <summary>A workbook's zip package, read as Python's <c>zipfile.ZipFile</c> reads it for openpyxl.</summary>
internal sealed class XlsxArchive
{
    private readonly Dictionary<string, byte[]> entries;

    private XlsxArchive(Dictionary<string, byte[]> entries) => this.entries = entries;

    /// <summary><c>ZipFile(file, 'r')</c>: every entry's bytes, by name.</summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <returns>The archive.</returns>
    /// <exception cref="PythonException"><c>zipfile.BadZipFile</c> when the bytes are not a zip file.</exception>
    public static XlsxArchive Open(byte[] bytes)
    {
        try
        {
            using ZipArchive zip = new(new MemoryStream(bytes), ZipArchiveMode.Read);
            Dictionary<string, byte[]> entries = new(StringComparer.Ordinal);
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                using Stream stream = entry.Open();
                using MemoryStream buffer = new();
                stream.CopyTo(buffer);
                entries[entry.FullName] = buffer.ToArray();
            }

            return new XlsxArchive(entries);
        }
        catch (InvalidDataException)
        {
            throw new PythonException("zipfile.BadZipFile", "File is not a zip file");
        }
    }

    /// <summary>Whether the archive holds <paramref name="name"/> (<c>name in namelist()</c>).</summary>
    /// <param name="name">The entry's name.</param>
    /// <returns>Whether it is there.</returns>
    public bool Contains(string name) => entries.ContainsKey(name);

    /// <summary><c>archive.read(name)</c>.</summary>
    /// <param name="name">The entry's name.</param>
    /// <returns>Its bytes.</returns>
    /// <exception cref="PythonException"><c>KeyError</c> when there is no such entry.</exception>
    public byte[] Read(string name) => entries.TryGetValue(name, out byte[]? bytes)
        ? bytes
        : throw new PythonException("KeyError", PythonStrings.Repr($"There is no item named {PythonStrings.Repr(name)} in the archive"));
}
