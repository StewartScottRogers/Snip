using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Reading;

/// <summary>jv_parse.c's <c>scan</c>: one byte of input outside the wait for an RS.</summary>
internal static class JqScanner
{
    private const byte RecordSeparator = 0x1E;
    private static readonly JqCharacterClass[] Classes = ClassTable();

    /// <summary>Scans one byte.</summary>
    /// <returns>A parse error message without its position, or <see langword="null"/>.</returns>
    /// <param name="state">The parser state.</param>
    /// <param name="character">The byte.</param>
    /// <param name="done">The value or event finished, if any.</param>
    /// <param name="produced">Whether this byte ends the step: a value is finished, or an RS restarted the parser with nothing finished.</param>
    public static string? Scan(JqParserState state, byte character, out JqValue? done, out bool produced)
    {
        done = null;
        produced = false;
        state.Column++;
        if (character == (byte)'\n')
        {
            state.Line++;
            state.Column = 0;
        }

        if (state.Seq && character == RecordSeparator)
        {
            produced = true;
            return ScanRecordSeparator(state, out done);
        }

        state.LastCharacterWasWhitespace = false;
        return state.Scan == JqScanState.Normal
            ? ScanNormal(state, character, out done, out produced)
            : ScanString(state, character, out done, out produced);
    }

    private static string? ScanRecordSeparator(JqParserState state, out JqValue? done)
    {
        done = null;
        if (state.WouldTruncate())
        {
            return TruncationError(state);
        }

        string? error = JqLiteralToken.Finish(state);
        if (error is null)
        {
            done = TakeRecord(state);
        }

        return error;
    }

    private static string TruncationError(JqParserState state)
    {
        return JqLiteralToken.Finish(state) is null && state.IsTopNumber()
            ? "Potentially truncated top-level numeric value"
            : "Truncated value";
    }

    private static JqValue? TakeRecord(JqParserState state)
    {
        JqValue? done = state.Scan == JqScanState.Normal ? state.TakeDone() : null;
        if (done is null)
        {
            state.Reset();
        }

        return done;
    }

    private static string? ScanNormal(JqParserState state, byte character, out JqValue? done, out bool produced)
    {
        done = null;
        JqCharacterClass characterClass = Classify(character);
        state.LastCharacterWasWhitespace = characterClass == JqCharacterClass.Whitespace;
        if (characterClass == JqCharacterClass.Literal)
        {
            state.Token.Add(character);
        }
        else
        {
            string? error = JqLiteralToken.Finish(state) ?? Structure(state, characterClass, character, ref done);
            if (error is not null)
            {
                produced = false;
                return error;
            }
        }

        done ??= state.TakeDone();
        produced = done is not null;
        return null;
    }

    private static string? Structure(JqParserState state, JqCharacterClass characterClass, byte character, ref JqValue? done)
    {
        done = state.TakeDone();
        if (characterClass == JqCharacterClass.Quote)
        {
            state.Scan = JqScanState.InString;
        }
        else if (characterClass == JqCharacterClass.Structure)
        {
            return state.Streaming ? JqStreamTokens.Apply(state, character) : JqTreeTokens.Apply(state, character);
        }

        return null;
    }

    private static string? ScanString(JqParserState state, byte character, out JqValue? done, out bool produced)
    {
        done = null;
        produced = false;
        if (character == (byte)'"' && state.Scan == JqScanState.InString)
        {
            string? error = JqStringToken.Finish(state);
            if (error is not null)
            {
                return error;
            }

            state.Scan = JqScanState.Normal;
            done = state.TakeDone();
            produced = done is not null;
            return null;
        }

        state.Token.Add(character);
        state.Scan = character == (byte)'\\' && state.Scan == JqScanState.InString
            ? JqScanState.InStringEscape
            : JqScanState.InString;
        return null;
    }

    private static JqCharacterClass Classify(byte character)
    {
        return Classes[character];
    }

    private static JqCharacterClass[] ClassTable()
    {
        JqCharacterClass[] classes = new JqCharacterClass[256];
        foreach (char whitespace in " \t\r\n")
        {
            classes[whitespace] = JqCharacterClass.Whitespace;
        }

        foreach (char structure in "[,]{:}")
        {
            classes[structure] = JqCharacterClass.Structure;
        }

        classes['"'] = JqCharacterClass.Quote;
        return classes;
    }
}
