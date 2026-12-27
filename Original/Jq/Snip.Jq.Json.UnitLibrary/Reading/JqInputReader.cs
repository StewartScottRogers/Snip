using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Reading;

/// <summary>
/// Turns jq's input bytes into its input values, as jq-1.8.2's <c>jq_util_input_next_input</c>
/// (<c>src/util.c</c>) does: JSON values (or <c>--seq</c> records or <c>--stream</c> events), or with
/// <c>-R</c> one string per line, and with <c>-s</c> everything as one array or string. The inputs
/// are read as one stream, so a value or a line may run on from one input into the next.
/// </summary>
public sealed class JqInputReader
{
    private readonly IEnumerator<ReadOnlyMemory<byte>> inputs;
    private readonly JqInputOptions options;
    private readonly JqJsonParser parser;
    private readonly List<byte> pending = [];
    private bool inputsEnded;
    private bool finalBufferGiven;
    private bool slurpTaken;

    /// <summary>Initializes a new instance of the <see cref="JqInputReader"/> class.</summary>
    /// <param name="inputs">The contents of each input in order (standard input, or each file).</param>
    /// <param name="options">The input options.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    public JqInputReader(IEnumerable<ReadOnlyMemory<byte>> inputs, JqInputOptions options, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(options);
        this.inputs = inputs.GetEnumerator();
        this.options = options;
        parser = new JqJsonParser(options.ParserOptions, cancellation);
    }

    /// <summary>Reads the next input value.</summary>
    /// <returns>A value, a parse error, or <see cref="JqReadResult.End"/>; never <see cref="JqReadResult.NeedInput"/>.</returns>
    public JqReadResult Next()
    {
        if (options.Slurp)
        {
            return slurpTaken ? JqReadResult.End : Slurp();
        }

        return options.RawInput ? NextLine() : NextParsed();
    }

    private JqReadResult Slurp()
    {
        slurpTaken = true;
        if (options.RawInput)
        {
            while (ReadInput())
            {
            }

            return JqReadResult.FromValue(new JqString(JqUtf8.Decode(pending.ToArray())));
        }

        List<JqValue> values = [];
        JqReadResult result = NextParsed();
        while (result.Outcome == JqReadOutcome.Value)
        {
            values.Add(result.Value!);
            result = NextParsed();
        }

        return result.Outcome == JqReadOutcome.Error ? result : JqReadResult.FromValue(new JqArray(values));
    }

    private JqReadResult NextLine()
    {
        int newline = pending.IndexOf((byte)'\n');
        while (newline < 0)
        {
            // What was searched holds no LF, so a long line is searched once, not again for every piece of it.
            int searched = pending.Count;
            if (!ReadInput())
            {
                break;
            }

            newline = pending.IndexOf((byte)'\n', searched);
        }

        return newline < 0 ? LastLine() : TakeLine(newline, newline + 1);
    }

    private JqReadResult LastLine()
    {
        return pending.Count == 0 ? JqReadResult.End : TakeLine(pending.Count, pending.Count);
    }

    private JqReadResult TakeLine(int length, int consumed)
    {
        string line = JqUtf8.Decode(pending.GetRange(0, length).ToArray());
        pending.RemoveRange(0, consumed);
        return JqReadResult.FromValue(new JqString(line));
    }

    /// <remarks>
    /// Once the last, empty buffer is given the parser always ends with a value, an error or the
    /// end, so the loop needs no other way out.
    /// </remarks>
    private JqReadResult NextParsed()
    {
        while (true)
        {
            if (parser.Remaining == 0 && !finalBufferGiven)
            {
                GiveParserNextBuffer();
            }

            JqReadResult result = parser.Next();
            if (result.Outcome != JqReadOutcome.NeedInput)
            {
                return result;
            }
        }
    }

    private void GiveParserNextBuffer()
    {
        if (inputs.MoveNext())
        {
            parser.SetBuffer(inputs.Current, isPartial: true);
            return;
        }

        finalBufferGiven = true;
        parser.SetBuffer(ReadOnlyMemory<byte>.Empty, isPartial: false);
    }

    private bool ReadInput()
    {
        if (inputsEnded || !inputs.MoveNext())
        {
            inputsEnded = true;
            return false;
        }

        pending.AddRange(inputs.Current.Span);
        return true;
    }
}
