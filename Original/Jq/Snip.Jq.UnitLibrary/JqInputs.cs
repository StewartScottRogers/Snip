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
/// and the number of files that could not be opened. Both the main loop and <c>input</c>/<c>inputs</c> read from it.
/// </summary>
internal sealed class JqInputs : IJqInputSource
{
    private const byte EndOfFile = 0x1A;
    private const string StandardInputName = "-";

    private readonly JqInputReader reader;
    private readonly IReadOnlyList<string> files;
    private readonly TextReader standardInput;
    private readonly JqSystem system;
    private readonly bool standardInputInTextMode;
    private readonly Action<string> writeError;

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

    /// <summary>Gets the number of input files that could not be opened.</summary>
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

    /// <summary>Splits bytes into lines, each ending in its LF but the last.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The lines.</returns>
    internal static IEnumerable<ReadOnlyMemory<byte>> SplitLines(ReadOnlyMemory<byte> bytes)
    {
        while (bytes.Length > 0)
        {
            int end = bytes.Span.IndexOf((byte)'\n');
            int length = end < 0 ? bytes.Length : end + 1;
            yield return bytes[..length];
            bytes = bytes[length..];
        }
    }

    private IEnumerable<ReadOnlyMemory<byte>> Chunks()
    {
        foreach (string file in files)
        {
            bool fromStandardInput = file == StandardInputName;
            CurrentLine = 0;
            CurrentFileName = new JqString(fromStandardInput ? "<stdin>" : file);
            foreach (ReadOnlyMemory<byte> line in fromStandardInput ? StandardInputLines() : FileLines(file))
            {
                CurrentLine += line.Span[^1] == (byte)'\n' ? 1 : 0;
                yield return line;
            }
        }
    }

    private IEnumerable<ReadOnlyMemory<byte>> FileLines(string file)
    {
        JqModuleFileContent content = system.Files.ReadInput(file);
        if (content.Bytes is null)
        {
            writeError($"jq: error: Could not open file {file}: {content.OpenFailure}\n");
            Failures++;
            return [];
        }

        return SplitLines(content.Bytes);
    }

    private IEnumerable<ReadOnlyMemory<byte>> StandardInputLines()
    {
        foreach (byte[] line in StandardInputTextLines())
        {
            bool ended = standardInputInTextMode && line.Contains(EndOfFile);
            byte[] bytes = standardInputInTextMode ? JqTextModeInput.Translate(line) : line;
            if (bytes.Length > 0)
            {
                yield return bytes;
            }

            if (ended)
            {
                yield break;
            }
        }
    }

    private IEnumerable<byte[]> StandardInputTextLines()
    {
        StringBuilder line = new();
        for (int next = standardInput.Read(); next >= 0; next = standardInput.Read())
        {
            line.Append((char)next);
            if (next == '\n')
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
