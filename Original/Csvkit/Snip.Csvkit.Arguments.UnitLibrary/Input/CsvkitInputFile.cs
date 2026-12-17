using System.IO.Compression;
using System.Text;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Arguments.Input;

/// <summary>
/// csvkit 2.2.0's <c>self.input_file</c>: <c>_open_input_file</c> and <c>LazyFile</c> (<c>csvkit/cli.py</c>
/// lines 32-70 and 268-294). Standard input when the path is absent or <c>-</c>; otherwise the file, opened
/// only when its lines are first read, decompressed by its <c>.gz</c> extension, decoded with <c>-e</c>, read
/// in universal newlines mode, with every NUL character removed from each line (ADR-0091).
/// </summary>
public sealed class CsvkitInputFile
{
    private readonly Func<IEnumerable<string>> readLines;

    private CsvkitInputFile(string? path, Func<IEnumerable<string>> readLines)
    {
        Path = path;
        this.readLines = readLines;
    }

    /// <summary>Gets the path as given, or <see langword="null"/> for standard input.</summary>
    public string? Path { get; }

    /// <summary>Gets a value indicating whether this is standard input (<c>self.input_file == sys.stdin</c>).</summary>
    public bool IsStandardInput => Path is null;

    /// <summary>
    /// Gets the lines, each with its <c>\n</c> ending, read when first enumerated. Standard input's lines end
    /// only at <c>\n</c>, as CPython reads <c>sys.stdin</c> on POSIX; a file's <c>\r\n</c> and <c>\r</c> read as <c>\n</c>.
    /// </summary>
    /// <exception cref="PythonException">The file cannot be opened (<c>FileNotFoundError</c>, <c>PermissionError</c>,
    /// <c>IsADirectoryError</c>), is not gzip data (<c>BadGzipFile</c>, <c>zlib.error</c>), has a compression snip does
    /// not read yet (<c>NotImplementedError</c>), or the encoding is unknown (<c>LookupError</c>).</exception>
    /// <exception cref="DecoderFallbackException">The file is not in the encoding (<c>UnicodeDecodeError</c>).</exception>
    public IEnumerable<string> Lines => ReadWhenEnumerated();

    /// <summary><c>_open_input_file(path)</c>: standard input, or the file at <paramref name="path"/>, opened lazily.</summary>
    /// <param name="path">The <c>FILE</c> operand, or <see langword="null"/>.</param>
    /// <param name="encoding">The <c>-e</c>/<c>--encoding</c> codec name, used for a file.</param>
    /// <param name="standardInput">Standard input, already decoded text.</param>
    /// <param name="openFile">Opens a file for reading.</param>
    /// <returns>The input file.</returns>
    public static CsvkitInputFile Open(string? path, string encoding, TextReader standardInput, Func<string, Stream> openFile)
    {
        ArgumentNullException.ThrowIfNull(encoding);
        ArgumentNullException.ThrowIfNull(standardInput);
        ArgumentNullException.ThrowIfNull(openFile);
        return string.IsNullOrEmpty(path) || path == "-"
            ? new CsvkitInputFile(null, () => SplitAfterNewlines(standardInput.ReadToEnd()))
            : new CsvkitInputFile(path, () => ReadFileLines(path, encoding, openFile));
    }

    /// <summary>Python's <c>os.path.splitext(path)[1]</c> on POSIX: the last extension of the last path component, ignoring its leading dots.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The extension with its dot, or an empty string.</returns>
    public static string Extension(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        string name = path[(path.LastIndexOf('/') + 1)..].TrimStart('.');
        int dot = name.LastIndexOf('.');
        return dot < 0 ? string.Empty : name[dot..];
    }

    /// <summary>Splits <paramref name="text"/> after each <c>\n</c>, as iterating a Python text file with lines ending in <c>\n</c> does.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The lines; the last has no ending when the text does not end with one.</returns>
    public static IReadOnlyList<string> SplitAfterNewlines(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<string> lines = [];
        int start = 0;
        while (start < text.Length)
        {
            int newline = text.IndexOf('\n', start);
            int end = newline < 0 ? text.Length : newline + 1;
            lines.Add(text[start..end]);
            start = end;
        }

        return lines;
    }

    private IEnumerable<string> ReadWhenEnumerated()
    {
        foreach (string line in readLines())
        {
            yield return line;
        }
    }

    private static IEnumerable<string> ReadFileLines(string path, string encoding, Func<string, Stream> openFile)
    {
        byte[] bytes = Decompress(path, ReadAllBytes(path, openFile));
        string text = PythonCodecs.Decode(bytes, encoding).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        return SplitAfterNewlines(text).Select(line => line.Replace("\0", string.Empty, StringComparison.Ordinal));
    }

    private static byte[] ReadAllBytes(string path, Func<string, Stream> openFile)
    {
        try
        {
            using Stream stream = openFile(path);
            using MemoryStream buffer = new();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new PythonException("FileNotFoundError", $"[Errno 2] No such file or directory: {PythonStrings.Repr(path)}");
        }
        catch (UnauthorizedAccessException)
        {
            throw Directory.Exists(path)
                ? new PythonException("IsADirectoryError", $"[Errno 21] Is a directory: {PythonStrings.Repr(path)}")
                : new PythonException("PermissionError", $"[Errno 13] Permission denied: {PythonStrings.Repr(path)}");
        }
    }

    private static byte[] Decompress(string path, byte[] bytes) => Extension(path) switch
    {
        ".gz" => Gunzip(bytes),
        ".bz2" or ".xz" => throw new PythonException("NotImplementedError", $"snip csv cannot read {Extension(path)} files yet"),
        _ => bytes,
    };

    private static byte[] Gunzip(byte[] bytes)
    {
        if (bytes.Length > 0 && !bytes.AsSpan().StartsWith((byte[])[0x1F, 0x8B]))
        {
            throw new PythonException("gzip.BadGzipFile", $"Not a gzipped file ({BytesRepr(bytes.AsSpan(0, Math.Min(2, bytes.Length)))})");
        }

        try
        {
            using GZipStream gzip = new(new MemoryStream(bytes), CompressionMode.Decompress);
            using MemoryStream buffer = new();
            gzip.CopyTo(buffer);
            return buffer.ToArray();
        }
        catch (InvalidDataException)
        {
            throw new PythonException("zlib.error", "Error -3 while decompressing data: invalid data");
        }
    }

    private static string BytesRepr(ReadOnlySpan<byte> bytes)
    {
        StringBuilder builder = new("b'");
        foreach (byte value in bytes)
        {
            builder.Append(value is >= 0x20 and < 0x7F and not (byte)'\'' and not (byte)'\\' ? ((char)value).ToString() : $"\\x{value:x2}");
        }

        return builder.Append('\'').ToString();
    }
}
