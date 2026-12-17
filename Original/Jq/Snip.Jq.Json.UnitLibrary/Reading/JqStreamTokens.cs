using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Reading;

/// <summary>jv_parse.c's <c>stream_token</c>: the structural characters when <c>--stream</c> events are read.</summary>
internal static class JqStreamTokens
{
    private static readonly Func<JqParserState, string?>[] Handlers =
    [
        OpenArray,
        OpenObject,
        Colon,
        Comma,
        CloseArray,
        CloseObject,
    ];

    public static string? Apply(JqParserState state, byte character)
    {
        return JqTokenHandlers.Apply(Handlers, state, character);
    }

    private static string? OpenArray(JqParserState state)
    {
        if (state.Next is not null)
        {
            return "Expected a separator between values";
        }

        string? error = CheckOpenAfter(state, '[');
        if (error is not null)
        {
            return error;
        }

        Push(state, new JqNumber(0), JqStreamLastSeen.OpenArray);
        return null;
    }

    private static string? OpenObject(JqParserState state)
    {
        if (state.LastSeen == JqStreamLastSeen.Value)
        {
            return "Expected a separator between values";
        }

        string? error = CheckOpenAfter(state, '{');
        if (error is not null)
        {
            return error;
        }

        Push(state, JqValue.Null, JqStreamLastSeen.OpenObject);
        return null;
    }

    private static string? CheckOpenAfter(JqParserState state, char opener)
    {
        if (state.LastSeen == JqStreamLastSeen.OpenObject)
        {
            return $"Expected string key after '{{', not '{opener}'";
        }

        if (state.LastSeen == JqStreamLastSeen.Comma && Last(state) is not JqNumber)
        {
            return $"Expected string key after ',' in object, not '{opener}'";
        }

        return null;
    }

    private static string? Colon(JqParserState state)
    {
        if (state.Path.Count == 0 || Last(state) is JqNumber)
        {
            return "':' not as part of an object";
        }

        // Inside a container a pending value always leaves the last token seen a value, so
        // jv_parse.c's other two checks here ("Expected string key before ':'" for nothing seen,
        // and "':' should follow a key") cannot fire and are left out.
        if (state.Next is null)
        {
            return "Expected string key before ':'";
        }

        if (state.Next is not JqString)
        {
            return "Object keys must be strings";
        }

        state.LastSeen = JqStreamLastSeen.Colon;
        state.Path[^1] = state.Next;
        state.Next = null;
        return null;
    }

    private static string? Comma(JqParserState state)
    {
        // A value is the last token seen only inside a container, so jv_parse.c's "',' not as part
        // of an object or array" cannot fire here and is left out.
        if (state.LastSeen != JqStreamLastSeen.Value)
        {
            return "Expected value before ','";
        }

        JqValue last = Last(state);
        if (last is JqNull)
        {
            return "Objects must consist of key:value pairs";
        }

        EmitLeaf(state, closing: false);
        state.Path[^1] = last is JqNumber index ? new JqNumber(index.Value + 1) : JqValue.Null;
        state.LastSeen = JqStreamLastSeen.Comma;
        return null;
    }

    private static string? CloseArray(JqParserState state)
    {
        if (state.Path.Count == 0)
        {
            return "Unmatched ']' at the top-level";
        }

        if (state.LastSeen == JqStreamLastSeen.Comma)
        {
            return "Expected another array element";
        }

        if (Last(state) is not JqNumber)
        {
            return "Unmatched ']' in the middle of an object";
        }

        Close(state, JqStreamLastSeen.OpenArray, new JqArray([]));
        return null;
    }

    private static string? CloseObject(JqParserState state)
    {
        string? error = CheckCloseObject(state);
        if (error is not null)
        {
            return error;
        }

        Close(state, JqStreamLastSeen.OpenObject, new JqObject([]));
        return null;
    }

    private static string? CheckCloseObject(JqParserState state)
    {
        if (state.Path.Count == 0)
        {
            return "Unmatched '}' at the top-level";
        }

        if (state.LastSeen == JqStreamLastSeen.Comma)
        {
            return "Expected another key:value pair";
        }

        JqValue last = Last(state);
        if (last is JqNumber)
        {
            return "Unmatched '}' in the middle of an array";
        }

        return state.Next is not null
            ? (last is JqString ? null : "Objects must consist of key:value pairs")
            : CheckCloseObjectWithoutValue(state.LastSeen);
    }

    /// <remarks>
    /// Inside an object with nothing pending, the last token seen is an open brace, a colon, a comma
    /// (refused before this) or a value, so jv_parse.c's "Unmatched '}'" and "Unmatched '}' in the
    /// middle of an array" checks here cannot fire and are left out.
    /// </remarks>
    private static string? CheckCloseObjectWithoutValue(JqStreamLastSeen lastSeen)
    {
        return lastSeen == JqStreamLastSeen.Colon ? "Missing value in key:value pair" : null;
    }

    /// <summary>Closes the innermost array or object: its last leaf (and the closing event), or an empty container as a leaf.</summary>
    private static void Close(JqParserState state, JqStreamLastSeen opened, JqValue empty)
    {
        bool wasEmpty = state.LastSeen == opened;
        if (!wasEmpty)
        {
            EmitLeaf(state, closing: true);
        }

        state.Path.RemoveAt(state.Path.Count - 1);
        state.Next = null;
        if (wasEmpty)
        {
            state.Output = [state.PathCopy, empty];
        }

        state.LastSeen = state.Path.Count == 0 ? JqStreamLastSeen.None : JqStreamLastSeen.Value;
    }

    private static void EmitLeaf(JqParserState state, bool closing)
    {
        if (state.Next is not null)
        {
            state.Output = closing ? [state.PathCopy, state.Next, JqValue.True] : [state.PathCopy, state.Next];
            state.Next = null;
        }
        else if (closing)
        {
            state.Output = [state.PathCopy];
        }
    }

    private static void Push(JqParserState state, JqValue pathElement, JqStreamLastSeen lastSeen)
    {
        state.Path.Add(pathElement);
        state.LastSeen = lastSeen;
    }

    private static JqValue Last(JqParserState state)
    {
        return state.Path[^1];
    }
}
