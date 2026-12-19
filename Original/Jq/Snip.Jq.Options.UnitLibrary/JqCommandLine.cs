using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq.Options;

/// <summary>
/// What jq-1.8.2's command line asked for, as <c>main</c> in <c>src/main.c</c> leaves it after its option
/// loop: the program, the input files, the option flags, the indentation and the named and positional arguments.
/// </summary>
public sealed record JqCommandLine
{
    /// <summary>Gets the program text (or with <see cref="FromFile"/>, the file holding it): the first operand, or <see langword="null"/> when none was given.</summary>
    public string? Program { get; init; }

    /// <summary>Gets the input files named after the program, in order; empty means standard input.</summary>
    public IReadOnlyList<string> InputFiles { get; init; } = [];

    /// <summary>Gets a value indicating whether <c>null</c> is the single input (<c>-n</c>, <c>--null-input</c>).</summary>
    public bool NullInput { get; init; }

    /// <summary>Gets a value indicating whether each input line is a string (<c>-R</c>, <c>--raw-input</c>).</summary>
    public bool RawInput { get; init; }

    /// <summary>Gets a value indicating whether every input is read into one value (<c>-s</c>, <c>--slurp</c>).</summary>
    public bool Slurp { get; init; }

    /// <summary>Gets a value indicating whether a string result is written unquoted (<c>-r</c>, <c>-j</c>, <c>--raw-output0</c>).</summary>
    public bool RawOutput { get; init; }

    /// <summary>Gets a value indicating whether no line feed follows each result (<c>-j</c>, <c>--raw-output0</c>).</summary>
    public bool NoLineFeed { get; init; }

    /// <summary>Gets a value indicating whether a NUL follows each result (<c>--raw-output0</c>).</summary>
    public bool NulAfterEachResult { get; init; }

    /// <summary>Gets a value indicating whether strings are written in ASCII with escapes (<c>-a</c>, <c>--ascii-output</c>).</summary>
    public bool AsciiOutput { get; init; }

    /// <summary>Gets a value indicating whether colour was asked for (<c>-C</c>, <c>--color-output</c>).</summary>
    public bool ColourOutput { get; init; }

    /// <summary>Gets a value indicating whether colour was turned off (<c>-M</c>, <c>--monochrome-output</c>); it wins over <see cref="ColourOutput"/>.</summary>
    public bool MonochromeOutput { get; init; }

    /// <summary>Gets a value indicating whether object keys are sorted on output (<c>-S</c>, <c>--sort-keys</c>).</summary>
    public bool SortKeys { get; init; }

    /// <summary>Gets a value indicating whether output is pretty-printed; <c>-c</c> turns it off, <c>--tab</c> and <c>--indent n</c> on.</summary>
    public bool Pretty { get; init; } = true;

    /// <summary>Gets the spaces per level when pretty: 2 by default, <c>--indent n</c>, and 0 after <c>-c</c> or <c>--tab</c>.</summary>
    public int IndentWidth { get; init; } = 2;

    /// <summary>Gets a value indicating whether each level is one tab (<c>--tab</c>, <c>--indent -1</c>).</summary>
    public bool UseTab { get; init; }

    /// <summary>Gets a value indicating whether output is flushed after each result (<c>--unbuffered</c>).</summary>
    public bool Unbuffered { get; init; }

    /// <summary>Gets a value indicating whether input and output are application/json-seq (<c>--seq</c>).</summary>
    public bool Seq { get; init; }

    /// <summary>Gets a value indicating whether input is parsed as stream events (<c>--stream</c>, <c>--stream-errors</c>).</summary>
    public bool Stream { get; init; }

    /// <summary>Gets a value indicating whether a streamed parse error is an array value (<c>--stream-errors</c>).</summary>
    public bool StreamErrors { get; init; }

    /// <summary>Gets a value indicating whether <see cref="Program"/> names a file to load the program from (<c>-f</c>, <c>--from-file</c>).</summary>
    public bool FromFile { get; init; }

    /// <summary>Gets a value indicating whether the exit status follows the last output (<c>-e</c>, <c>--exit-status</c>).</summary>
    public bool ExitStatus { get; init; }

    /// <summary>Gets a value indicating whether the streams are binary (<c>-b</c>, <c>--binary</c>): on Windows no CR LF translation; elsewhere accepted and without effect.</summary>
    public bool Binary { get; init; }

    /// <summary>Gets the module search directories as given (<c>-L dir</c>, <c>-Ldir</c>, <c>--library-path dir</c>), or <see langword="null"/> when none was given and jq's default list applies.</summary>
    public IReadOnlyList<string>? LibraryPaths { get; init; }

    /// <summary>Gets <c>$ARGS.named</c>: <c>--arg</c>, <c>--argjson</c>, <c>--slurpfile</c> and <c>--rawfile</c> values in the order given; the first use of a name wins.</summary>
    public JqObject NamedArguments { get; init; } = new([]);

    /// <summary>Gets <c>$ARGS.positional</c>: the operands after <c>--args</c> (strings) or <c>--jsonargs</c> (JSON values).</summary>
    public JqArray PositionalArguments { get; init; } = new([]);

    /// <summary>Gets a value indicating whether the compiled program's disassembly is printed (<c>--debug-dump-disasm</c>).</summary>
    public bool DumpDisassembly { get; init; }

    /// <summary>Gets a value indicating whether execution is traced (<c>--debug-trace</c>).</summary>
    public bool DebugTrace { get; init; }

    /// <summary>Gets a value indicating whether execution is traced with every stack value (<c>--debug-trace=all</c>).</summary>
    public bool DebugTraceAll { get; init; }

    /// <summary>Gets <c>$ARGS</c>: <c>{"positional": [...], "named": {...}}</c>.</summary>
    /// <returns>The value of <c>$ARGS</c>.</returns>
    public JqObject ToArgsValue()
    {
        return new JqObject(
        [
            new KeyValuePair<string, JqValue>("positional", PositionalArguments),
            new KeyValuePair<string, JqValue>("named", NamedArguments),
        ]);
    }

    /// <summary>Gets how the inputs are read: <c>-R</c>, <c>-s</c>, <c>--seq</c>, <c>--stream</c> and <c>--stream-errors</c>.</summary>
    /// <returns>The input options.</returns>
    public JqInputOptions ToInputOptions()
    {
        JqParserOptions parser = (Seq ? JqParserOptions.Seq : JqParserOptions.None)
            | (Stream ? JqParserOptions.Stream : JqParserOptions.None)
            | (StreamErrors ? JqParserOptions.StreamErrors : JqParserOptions.None);
        return new JqInputOptions(RawInput, Slurp, parser);
    }

    /// <summary>
    /// Says whether results are written in colour: <c>-M</c> turns it off, else <c>-C</c> turns it on, else
    /// <paramref name="colourByDefault"/> decides (jq colours by default only when standard output is a terminal
    /// and <c>NO_COLOR</c> is unset or empty).
    /// </summary>
    /// <param name="colourByDefault">Whether output would be coloured with neither <c>-C</c> nor <c>-M</c>.</param>
    /// <returns><see langword="true"/> to write colour.</returns>
    public bool WritesColour(bool colourByDefault)
    {
        return !MonochromeOutput && (ColourOutput || colourByDefault);
    }

    /// <summary>Gets how each result is written: the dump options and <c>-r</c>, <c>-j</c>, <c>--raw-output0</c> and <c>--seq</c>.</summary>
    /// <param name="colours">The colours to write with, or <see langword="null"/> for monochrome output (see <see cref="WritesColour"/>).</param>
    /// <returns>The output options.</returns>
    public JqOutputOptions ToOutputOptions(JqColours? colours)
    {
        JqDumpOptions dump = new()
        {
            Pretty = Pretty,
            IndentWidth = IndentWidth,
            UseTab = UseTab,
            Ascii = AsciiOutput,
            SortKeys = SortKeys,
            Colours = colours,
        };
        return new JqOutputOptions
        {
            Dump = dump,
            RawOutput = RawOutput,
            NoLineFeed = NoLineFeed,
            NulAfterEachResult = NulAfterEachResult,
            Seq = Seq,
        };
    }
}
