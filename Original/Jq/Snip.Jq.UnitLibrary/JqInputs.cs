using System.Diagnostics.CodeAnalysis;
using System.Text;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.Modules;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;

namespace Snip.Jq;

/// <summary>
/// jq-1.8.2's input state (<c>jq_util_input_*</c> in <c>src/util.c</c>): the input files in order (<c>-</c> and
/// no file at all being standard input), read a line at a time, with the name and line count of the one being read
/// and the number of files that could not be opened or read. Both the main loop and <c>input</c>/<c>inputs</c> read from
/// it. A file is read as the values are asked for, in jq's own pieces (<see cref="JqInputPieces"/>), never whole.
/// </summary>
internal sealed class JqInputs : IJqInputSource, IDisposable
{
    private const int FileBlockLength = 65536;
    private const int StandardInputBlockLength = 4096;
    private const string StandardInputName = "-";

    private readonly JqInputReader reader;
    private readonly IReadOnlyList<string> files;
    private readonly TextReader standardInput;
    private readonly JqSystem system;
    private readonly bool standardInputInTextMode;
    private readonly Action<string> writeError;
    private Stream? openFile;

    /// <summary>Initializes a new instance of the <see cref="JqInputs"/> class.</summary>
    /// <param name="files">The input files; empty reads standard input.</param>
    /// <param name="options">How the inputs are turned into values.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="system">The disk files are read from, and the platform.</param>
    /// <param name="binary">Whether <c>-b</c> was given, so standard input is not read in text mode on Windows.</param>
    /// <param name="writeError">Writes a message to standard error.</param>
    /// <param name="cancellation">Stops the reading.</param>
    public JqInputs(IReadOnlyList<string> files, JqInputOptions options, TextReader standardInput, JqSystem system, bool binary, Action<string> writeError, CancellationToken cancellation = default)
    {
        this.files = files.Count == 0 ? [StandardInputName] : files;
        this.standardInput = standardInput;
        this.system = system;
        this.writeError = writeError;
        standardInputInTextMode = system.Windows && !binary;
        reader = new JqInputReader(Chunks(), options, cancellation);
    }

    /// <summary>Gets the name of the file being read (<c>"&lt;stdin&gt;"</c> for standard input), or <c>null</c> before the first.</summary>
    public JqValue CurrentFileName { get; private set; } = JqValue.Null;

    /// <summary>Gets the number of lines read so far from the file being read.</summary>
    public int CurrentLine { get; private set; }

    /// <summary>Gets the number of input files that could not be opened or read to their end.</summary>
    public int Failures { get; private set; }

    /// <summary>Gets where reading is, as jq's error messages give it: <c>file:line</c>, or <c>&lt;unknown&gt;</c> before the first file.</summary>
    public string Position => CurrentFileName is JqString name ? $"{name.Value}:{CurrentLine}" : "<unknown>";

    /// <summary>Reads the next input value.</summary>
    /// <returns>A value, a parse error or the end.</returns>
    public JqReadResult Next() => reader.Next();

    /// <inheritdoc/>
    /// <exception cref="JqError">The next input is not valid JSON: the parse error, which <c>try</c> catches.</exception>
    public bool TryReadNext([NotNullWhen(true)] out JqValue? value)
    {
        JqReadResult result = reader.Next();
        if (result.Outcome == JqReadOutcome.Error)
        {
            throw new JqError(result.ErrorMessage!);
        }

        value = result.Value;
        return value is not null;
    }

    /// <summary>Closes the input file being read, when the run ends before its end.</summary>
    public void Dispose() => openFile?.Dispose();

    private IEnumerable<ReadOnlyMemory<byte>> Chunks()
    {
        foreach (string file in files)
        {
            bool fromStandardInput = file == StandardInputName;
            CurrentLine = 0;
            CurrentFileName = new JqString(fromStandardInput ? "<stdin>" : file);
            foreach (ReadOnlyMemory<byte> piece in fromStandardInput ? StandardInputPieces() : FilePieces(file))
            {
                CurrentLine += piece.Span[^1] == (byte)'\n' ? 1 : 0;
                yield return piece;
            }
        }
    }

    private IEnumerable<ReadOnlyMemory<byte>> StandardInputPieces() => Pieces(Blocks(standardInput), standardInputInTextMode);

    private static IEnumerable<ReadOnlyMemory<byte>> Pieces(IEnumerable<ReadOnlyMemory<byte>> blocks, bool textMode) =>
        JqInputPieces.Cut(textMode ? JqTextModeInput.TranslateBlocks(blocks) : blocks);

    /// <summary>A file's pieces. Input files are read in text mode on Windows, <c>-b</c> or not.</summary>
    private IEnumerable<ReadOnlyMemory<byte>> FilePieces(string file)
    {
        JqInputFile input = system.Files.OpenInput(file);
        if (input.Content is null)
        {
            writeError($"jq: error: Could not open file {file}: {input.OpenFailure}\n");
            Failures++;
            return [];
        }

        openFile = input.Content;
        return Pieces(FileBlocks(input.Content), system.Windows);
    }

    private IEnumerable<ReadOnlyMemory<byte>> FileBlocks(Stream content)
    {
        using (content)
        {
            byte[] block = new byte[FileBlockLength];
            for (int length = ReadBlock(content, block); length > 0; length = ReadBlock(content, block))
            {
                yield return block.AsMemory(0, length);
            }
        }
    }

    /// <summary>Reads more of a file; a failure to is reported, counted and taken as the file's end.</summary>
    private int ReadBlock(Stream content, byte[] block)
    {
        try
        {
            return content.Read(block, 0, block.Length);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            writeError($"jq: error: {JqDiskFiles.Reason(exception)}\n");
            Failures++;
            return 0;
        }
    }

    /// <summary>Standard input, a line at a time so that each is read as it arrives, and a long line in parts.</summary>
    /// <param name="standardInput">Standard input.</param>
    /// <returns>Its bytes.</returns>
    internal static IEnumerable<ReadOnlyMemory<byte>> Blocks(TextReader standardInput)
    {
        StringBuilder line = new();
        for (int next = standardInput.Read(); next >= 0; next = standardInput.Read())
        {
            line.Append((char)next);
            if (next == '\n' || (line.Length >= StandardInputBlockLength && !char.IsHighSurrogate((char)next)))
            {
                yield return Encoding.UTF8.GetBytes(line.ToString());
                line.Clear();
            }
        }

        if (line.Length > 0)
        {
            yield return Encoding.UTF8.GetBytes(line.ToString());
        }
    }
}
