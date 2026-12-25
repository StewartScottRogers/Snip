using Snip.Decompression;
using Snip.Miller.Options;
using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>
/// Opens what records are read from, for the main input and for <c>join</c>'s left file alike, as mlr 6.24.0's
/// <c>OpenFileForRead</c> and <c>OpenStdin</c> do: a <c>file://</c> name is the path after it, taken as it is written, and gzip, zlib
/// and bzip2 data is decompressed as it is read, by the <c>--gzin</c>, <c>--zin</c> or <c>--bz2in</c> flag or else by the end of the file's name.
/// The command of <c>--prepipe</c> or <c>--prepipex</c> replaces all of that.
/// </summary>
/// <param name="files">The files.</param>
/// <param name="standardError">Where XTAB input that is damaged is reported while the run goes on.</param>
/// <param name="prepipe">Starts the command an input is read through.</param>
internal sealed class MillerInputOpener(IMillerFiles files, TextWriter standardError, MillerPrepipe prepipe)
{
    private const string FileScheme = "file://";

    /// <summary>More than a decompressed segment holds, so that a <see cref="StreamReader"/> gives what came before damaged data and only then fails.</summary>
    private const int ReaderBufferSize = 2 * MillerInputDecompression.LargestSegment;

    private static readonly string[] JsonFormats = ["json", "jsonl"];

    private static readonly (string Suffix, MillerFileInputEncoding Encoding)[] EncodingsBySuffix =
    [
        (".bz2", MillerFileInputEncoding.Bzip2),
        (".gz", MillerFileInputEncoding.Gzip),
        (".z", MillerFileInputEncoding.Zlib),
        (".zst", MillerFileInputEncoding.Zstd),
    ];

    /// <summary>Gets what tells whether the verbs ignore every further record, so that a command that never ends may be left (<see cref="HeadLimitedCommandOutput"/>).</summary>
    public Func<bool> IgnoresFurtherRecords { get; init; } = () => false;

    /// <summary>Gets the clock that measures how long such a command is still read.</summary>
    public TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <summary>
    /// Gets a value indicating whether input that fails as it is read, or JSON with bytes that are not UTF-8, stops the run: the file is to
    /// be replaced, so nothing in it may be lost (<see cref="MillerLosslessInput"/>). A command's output is not checked, since <c>-I</c> refuses <c>--prepipe</c>.
    /// </summary>
    public bool StopsAtLostInput { get; init; }

    /// <summary>Says why snip does not open an input that mlr would: it is on the network, or zstd data. A command reads any.</summary>
    /// <param name="fileName">The input's name on the command line.</param>
    /// <param name="reader">The options it is read with.</param>
    /// <returns>The line for standard error, for exit code 2, or <see langword="null"/> when snip opens it.</returns>
    public static string? Refusal(string fileName, MillerReaderOptions reader)
    {
        if (MillerPrepipe.IsAskedForBy(reader))
        {
            return null;
        }

        if (fileName.StartsWith("http://", StringComparison.Ordinal) || fileName.StartsWith("https://", StringComparison.Ordinal))
        {
            return $"snip data: reading {fileName} is not supported, by design: Snip never touches the network.\n";
        }

        return EncodingOf(fileName, reader) == MillerFileInputEncoding.Zstd ? "snip data: zstd input is not yet ported from Miller.\n" : null;
    }

    /// <summary>Opens a file.</summary>
    /// <param name="fileName">The file's name on the command line.</param>
    /// <param name="reader">The options it is read with.</param>
    /// <returns>Its text. Reading damaged compressed data throws an <see cref="IOException"/> with Go's message, after the text before the damage.</returns>
    /// <exception cref="IOException">It cannot be opened, or does not start as its compression does; the message is Go's.</exception>
    /// <exception cref="MillerStopException">snip does not open it (<see cref="Refusal"/>).</exception>
    public TextReader Open(string fileName, MillerReaderOptions reader)
    {
        string? refusal = Refusal(fileName, reader);
        if (refusal is not null)
        {
            throw new MillerStopException(refusal) { ExitCode = 2 };
        }

        if (MillerPrepipe.IsAskedForBy(reader))
        {
            return this.StartPrepipe(fileName, reader);
        }

        Stream file = files.OpenInput(fileName.StartsWith(FileScheme, StringComparison.Ordinal) ? fileName[FileScheme.Length..] : fileName);
        try
        {
            return this.Text(file, EncodingOf(fileName, reader), reader, file, fileName);
        }
        catch (IOException)
        {
            file.Dispose();
            throw;
        }
    }

    /// <summary>Gives standard input's text, through a command or decompressed only when a flag says so.</summary>
    /// <param name="standardInput">Standard input, of which nothing has been read.</param>
    /// <param name="reader">The options it is read with.</param>
    /// <returns>Its text, as <see cref="Open"/> gives a file's. Closing it leaves decompressed standard input open.</returns>
    /// <exception cref="IOException">It does not start as its compression does; the message is Go's.</exception>
    public TextReader OpenStandardInput(TextReader standardInput, MillerReaderOptions reader)
    {
        if (MillerPrepipe.IsAskedForBy(reader))
        {
            return this.StartPrepipe(string.Empty, reader);
        }

        return reader.FileInputEncoding == MillerFileInputEncoding.Default
            ? standardInput
            : this.Text(BytesOf(standardInput), reader.FileInputEncoding, reader, null, "(stdin)");
    }

    /// <summary>Tells how an input is compressed: as a flag says, or else as its name does.</summary>
    /// <param name="fileName">The input's name.</param>
    /// <param name="reader">The options it is read with.</param>
    /// <returns>The compression; the default is none.</returns>
    internal static MillerFileInputEncoding EncodingOf(string fileName, MillerReaderOptions reader) =>
        reader.FileInputEncoding == MillerFileInputEncoding.Default
            ? EncodingsBySuffix.FirstOrDefault(known => fileName.EndsWith(known.Suffix, StringComparison.Ordinal)).Encoding
            : reader.FileInputEncoding;

    /// <summary>Gives the bytes a reader reads.</summary>
    /// <param name="input">The reader, of which nothing has been read.</param>
    /// <returns>Its stream when it has one, else its text as <see cref="MillerTextEncoding"/>.</returns>
    internal static Stream BytesOf(TextReader input) => input is StreamReader reader
        ? reader.BaseStream
        : new MemoryStream(MillerTextEncoding.Instance.GetBytes(input.ReadToEnd()));

    /// <summary>Gives the text a command writes, with every byte and a byte order mark kept as data.</summary>
    private StreamReader StartPrepipe(string fileName, MillerReaderOptions reader) =>
        new(new HeadLimitedCommandOutput(prepipe.Start(fileName, reader), this.IgnoresFurtherRecords, this.Clock), MillerTextEncoding.Instance, detectEncodingFromByteOrderMarks: false);

    private StreamReader Text(Stream input, MillerFileInputEncoding encoding, MillerReaderOptions reader, Stream? closedWithIt, string fileName)
    {
        if (this.StopsAtLostInput)
        {
            IEnumerable<ReadOnlyMemory<byte>> read = encoding == MillerFileInputEncoding.Default
                ? MillerLosslessInput.SegmentsOf(input)
                : MillerInputDecompression.Decompress(new CompressedInput(input), encoding);
            read = MillerLosslessInput.Check(read);
            read = JsonFormats.Contains(reader.InputFileFormat) ? MillerLosslessInput.CheckUtf8(read, fileName) : read;
            return new DecompressedText(closedWithIt, new DecompressedStream(read));
        }

        if (encoding == MillerFileInputEncoding.Default)
        {
            return new StreamReader(input, MillerTextEncoding.Instance, detectEncodingFromByteOrderMarks: false);
        }

        IEnumerable<ReadOnlyMemory<byte>> segments = MillerInputDecompression.Decompress(new CompressedInput(input), encoding);
        if (reader.InputFileFormat == "xtab")
        {
            segments = this.ReportDamage(segments);
        }

        return new DecompressedText(closedWithIt, new DecompressedStream(segments));
    }

    /// <summary>Writes what is wrong with damaged data before it ends the input: mlr does for XTAB alone, whose exit code stays 0.</summary>
    private IEnumerable<ReadOnlyMemory<byte>> ReportDamage(IEnumerable<ReadOnlyMemory<byte>> segments)
    {
        using IEnumerator<ReadOnlyMemory<byte>> remaining = segments.GetEnumerator();
        while (this.MoveNextOrReport(remaining))
        {
            yield return remaining.Current;
        }
    }

    private bool MoveNextOrReport(IEnumerator<ReadOnlyMemory<byte>> segments)
    {
        try
        {
            return segments.MoveNext();
        }
        catch (IOException exception)
        {
            standardError.Write($"mlr: {exception.Message}\n");
            throw;
        }
    }

    /// <summary>Decompressed or checked text that closes the file with it, also when none of it was read.</summary>
    private sealed class DecompressedText(Stream? compressed, DecompressedStream decompressed)
        : StreamReader(decompressed, MillerTextEncoding.Instance, detectEncodingFromByteOrderMarks: false, ReaderBufferSize)
    {
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            compressed?.Dispose();
        }
    }
}
