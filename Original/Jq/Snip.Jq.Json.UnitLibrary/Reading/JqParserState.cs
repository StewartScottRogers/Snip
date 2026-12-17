using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Reading;

/// <summary>The state jv_parse.c keeps in <c>struct jv_parser</c>, shared by the scanner and the token handlers.</summary>
internal sealed class JqParserState(JqParserOptions options)
{
    public bool Streaming { get; } = options.HasFlag(JqParserOptions.Stream);

    public bool Seq { get; } = options.HasFlag(JqParserOptions.Seq);

    public bool StreamErrors { get; } = options.HasFlag(JqParserOptions.Stream) && options.HasFlag(JqParserOptions.StreamErrors);

    /// <summary>Gets the open arrays (a list of values), objects (a list of members) and pending keys (a string) of the whole-value parser.</summary>
    public List<object> Stack { get; } = [];

    /// <summary>Gets the streaming parser's path: an index, a key, or null for a key not yet read.</summary>
    public List<JqValue> Path { get; } = [];

    public List<byte> Token { get; } = [];

    public JqStreamLastSeen LastSeen { get; set; }

    public JqValue[]? Output { get; set; }

    public JqValue? Next { get; set; }

    public int Line { get; set; } = 1;

    public int Column { get; set; }

    public JqScanState Scan { get; set; } = options.HasFlag(JqParserOptions.Seq) ? JqScanState.WaitingForRecordSeparator : JqScanState.Normal;

    public bool LastCharacterWasWhitespace { get; set; }

    public JqArray PathCopy => new(Path);

    /// <summary>jv_parse.c's <c>value</c>: the next value is ready, unless one already waits for a separator.</summary>
    public string? SetValue(JqValue value)
    {
        if (Next is not null || (Streaming && LastSeen == JqStreamLastSeen.Value))
        {
            return "Expected separator between values";
        }

        if (Streaming)
        {
            LastSeen = Path.Count > 0 ? JqStreamLastSeen.Value : JqStreamLastSeen.None;
        }

        Next = value;
        return null;
    }

    /// <summary>jv_parse.c's <c>check_done</c>: takes a finished value or event, if there is one.</summary>
    public JqValue? TakeDone()
    {
        return Streaming ? TakeStreamDone() : TakeTreeDone();
    }

    /// <summary>jv_parse.c's <c>check_truncation</c>: whether an RS now would cut a value short.</summary>
    public bool WouldTruncate()
    {
        return Streaming ? StreamWouldTruncate() : TreeWouldTruncate();
    }

    /// <summary>
    /// jv_parse.c's <c>is_top_num</c>, asked only after a truncation. A streaming parser never has a
    /// number pending outside every container then (it is taken as an event at once), so only the
    /// whole-value parser can answer yes.
    /// </summary>
    public bool IsTopNumber()
    {
        return !Streaming && Stack.Count == 0 && Next is JqNumber;
    }

    public bool IsInsideValue()
    {
        return Streaming ? Path.Count != 0 : Stack.Count != 0;
    }

    /// <summary>jv_parse.c's <c>parser_reset</c>.</summary>
    public void Reset()
    {
        Path.Clear();
        LastSeen = JqStreamLastSeen.None;
        Output = null;
        Next = null;
        Stack.Clear();
        Token.Clear();
        Scan = JqScanState.Normal;
    }

    // jv_parse.c also counts a scalar (a number, for whole values) pending outside every container
    // as cut short; the scanner has always taken such a value as finished before an RS arrives, so
    // those terms are left out.
    private bool StreamWouldTruncate()
    {
        return Path.Count > 0;
    }

    private bool TreeWouldTruncate()
    {
        return !LastCharacterWasWhitespace && (Stack.Count > 0 || Token.Count > 0);
    }

    private JqValue? TakeTreeDone()
    {
        if (Stack.Count != 0 || Next is null)
        {
            return null;
        }

        JqValue done = Next;
        Next = null;
        return done;
    }

    private JqValue? TakeStreamDone()
    {
        if (Path.Count == 0 && Next is not null)
        {
            JqArray leaf = new([PathCopy, Next]);
            Next = null;
            return leaf;
        }

        if (Output is null)
        {
            return null;
        }

        JqValue[] output = Output;
        Output = output.Length > 2 ? [output[0]] : null;
        return new JqArray(output.Length > 2 ? output[..2] : output);
    }
}
