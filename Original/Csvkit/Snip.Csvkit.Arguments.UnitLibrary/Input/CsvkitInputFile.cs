using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input.Decompression;

namespace Snip.Csvkit.Arguments.Input;

/// <summary>
/// csvkit 2.2.0's <c>self.input_file</c>: <c>_open_input_file</c> and <c>LazyFile</c> (<c>csvkit/cli.py</c>
/// lines 32-70 and 268-294). Standard input when the path is absent or <c>-</c>; otherwise the file, opened
/// only when its lines are first read, decompressed by its <c>.gz</c>, <c>.bz2</c> or <c>.xz</c> extension, decoded with <c>-e</c>, read
/// in universal newlines mode, with every NUL character removed from each line (ADR-0091).
/// </summary>
public sealed class CsvkitInputFile
{
    private readonly Func<CsvkitInputFile, IEnumerable<string>> readLines;

    private CsvkitInputFile(string? path, Func<CsvkitInputFile, IEnumerable<string>> readLines)
    {
        Path = path;
        this.readLines = readLines;
    }

    /// <summary>Gets the path as given, or <see langword="null"/> for standard input.</summary>
    public string? Path { get; }

    /// <summary>Gets a value indicating whether this is standard input (<c>self.input_file == sys.stdin</c>).</summary>
    public bool IsStandardInput => Path is null;

    /// <summary>
    /// Gets the bytes of standard input, as <c>sys.stdin.buffer</c> holds them, once <see cref="Lines"/> has decoded them;
    /// <see langword="null"/> for a file, before that, or when standard input was given as text.
    /// </summary>
    public byte[]? BufferBytes { get; private set; }

    /// <summary>
    /// Gets the lines, each with its <c>\n</c> ending, read when first enumerated. Standard input's lines end
    /// only at <c>\n</c>, as CPython reads <c>sys.stdin</c> on POSIX; a file's <c>\r\n</c> and <c>\r</c> read as <c>\n</c>.
    /// </summary>
    /// <exception cref="PythonException">The file cannot be opened (<c>FileNotFoundError</c>, <c>PermissionError</c>,
    /// <c>IsADirectoryError</c> off Windows, <c>OSError</c> itself, or <c>ValueError</c> for a name holding NUL), is not in the format of its extension (<c>gzip.BadGzipFile</c>, <c>zlib.error</c>,
    /// <c>_lzma.LZMAError</c>, <c>OSError</c>), is a truncated <c>.gz</c>, <c>.bz2</c> or <c>.xz</c> file (<c>EOFError</c>) or one that holds more than snip can (<c>MemoryError</c>), uses an
    /// xz filter snip does not read yet (<c>NotImplementedError</c>), or the encoding is unknown (<c>LookupError</c>).</exception>
    /// <exception cref="DecoderFallbackException">The file or standard input is not in the encoding (<c>UnicodeDecodeError</c>).</exception>
    public IEnumerable<string> Lines => ReadWhenEnumerated();

    /// <summary><c>_open_input_file(path)</c>: standard input, or the file at <paramref name="path"/>, opened lazily.</summary>
    /// <param name="path">The <c>FILE</c> operand, or <see langword="null"/>.</param>
    /// <param name="encoding">The <c>-e</c>/<c>--encoding</c> codec name, which decodes the input.</param>
    /// <param name="standardInput">Standard input, as <see cref="StandardInput"/> takes it.</param>
    /// <param name="openFile">Opens a file for reading.</param>
    /// <returns>The input file.</returns>
    /// <exception cref="PythonException">Standard input with an unknown encoding (<c>LookupError</c>), as
    /// <c>sys.stdin.reconfigure</c> raises it (cli.py line 276).</exception>
    public static CsvkitInputFile Open(string? path, string encoding, TextReader standardInput, Func<string, Stream> openFile)
    {
        ArgumentNullException.ThrowIfNull(encoding);
        ArgumentNullException.ThrowIfNull(standardInput);
        ArgumentNullException.ThrowIfNull(openFile);
        if (!string.IsNullOrEmpty(path) && path != "-")
        {
            return new CsvkitInputFile(path, _ => ReadFileLines(path, encoding, openFile));
        }

        _ = PythonCodecs.Decode([], encoding);
        return StandardInput(standardInput, encoding);
    }

    /// <summary>
    /// <c>sys.stdin</c> reconfigured with <c>-e</c> (cli.py line 276), read when first enumerated. A
    /// <see cref="StreamReader"/> of UTF-8, as the console hands a redirected standard input, is read as its bytes and
    /// decoded with <paramref name="encoding"/>; any other reader's text was decoded by its owner and is taken as it is
    /// (ADR-0533). An unknown encoding is found when the bytes are read; <see cref="Open"/> finds it at once.
    /// </summary>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="encoding">The <c>-e</c>/<c>--encoding</c> codec name.</param>
    /// <returns>The input file.</returns>
    public static CsvkitInputFile StandardInput(TextReader standardInput, string encoding)
    {
        ArgumentNullException.ThrowIfNull(standardInput);
        ArgumentNullException.ThrowIfNull(encoding);
        return new CsvkitInputFile(null, file => file.ReadStandardInput(standardInput, encoding));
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
        foreach (string line in readLines(this))
        {
            yield return line;
        }
    }

    private IReadOnlyList<string> ReadStandardInput(TextReader standardInput, string encoding)
    {
        if (standardInput is not StreamReader { CurrentEncoding: UTF8Encoding } reader)
        {
            return SplitAfterNewlines(standardInput.ReadToEnd());
        }

        using MemoryStream buffer = new();
        reader.BaseStream.CopyTo(buffer);
        BufferBytes = buffer.ToArray();
        return SplitAfterNewlines(PythonCodecs.Decode(BufferBytes, encoding));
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
        catch (Exception error) when (PythonOpenError.Translates(error))
        {
            throw PythonOpenError.From(error, path);
        }
    }

    private static byte[] Decompress(string path, byte[] bytes) => Extension(path) switch
    {
        ".gz" => CompressedFile.DecompressGzip(bytes),
        ".bz2" => CompressedFile.DecompressBzip2(bytes),
        ".xz" => CompressedFile.DecompressXz(bytes),
        _ => bytes,
    };
}
