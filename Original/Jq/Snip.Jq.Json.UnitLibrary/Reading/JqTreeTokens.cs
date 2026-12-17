using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Reading;

/// <summary>jv_parse.c's <c>parse_token</c>: the structural characters when whole values are read.</summary>
internal static class JqTreeTokens
{
    private const int MaximumDepth = 10000;

    private static readonly Func<JqParserState, string?>[] Handlers =
    [
        state => Open(state, new List<JqValue>()),
        state => Open(state, new List<KeyValuePair<string, JqValue>>()),
        Colon,
        Comma,
        CloseArray,
        CloseObject,
    ];

    public static string? Apply(JqParserState state, byte character)
    {
        return JqTokenHandlers.Apply(Handlers, state, character);
    }

    private static string? Open(JqParserState state, object container)
    {
        if (state.Stack.Count >= MaximumDepth)
        {
            return "Exceeds depth limit for parsing";
        }

        if (state.Next is not null)
        {
            return "Expected separator between values";
        }

        state.Stack.Add(container);
        return null;
    }

    private static string? Colon(JqParserState state)
    {
        if (state.Next is null)
        {
            return "Expected string key before ':'";
        }

        if (Top(state) is not List<KeyValuePair<string, JqValue>>)
        {
            return "':' not as part of an object";
        }

        if (state.Next is not JqString)
        {
            return "Object keys must be strings";
        }

        state.Stack.Add(state.Next);
        state.Next = null;
        return null;
    }

    private static string? Comma(JqParserState state)
    {
        if (state.Next is null)
        {
            return "Expected value before ','";
        }

        // jv_parse.c's "',' not as part of an object or array" needs a value pending outside every
        // container, which the scanner has always taken as finished before it reaches the comma.
        return Top(state) switch
        {
            List<JqValue> array => AppendElement(state, array),
            JqString => SetMember(state),
            _ => "Objects must consist of key:value pairs",
        };
    }

    private static string? CloseArray(JqParserState state)
    {
        if (Top(state) is not List<JqValue> array)
        {
            return "Unmatched ']'";
        }

        if (state.Next is not null)
        {
            AppendElement(state, array);
        }
        else if (array.Count != 0)
        {
            return "Expected another array element";
        }

        Pop(state);
        state.Next = new JqArray(array);
        return null;
    }

    private static string? CloseObject(JqParserState state)
    {
        object? top = Top(state);
        if (top is null)
        {
            return "Unmatched '}'";
        }

        string? error = state.Next is not null ? CloseObjectAfterValue(state, top) : CloseObjectWithoutValue(top);
        if (error is not null)
        {
            return error;
        }

        state.Next = new JqObject((List<KeyValuePair<string, JqValue>>)Pop(state));
        return null;
    }

    private static string? CloseObjectAfterValue(JqParserState state, object top)
    {
        return top is JqString ? SetMember(state) : "Objects must consist of key:value pairs";
    }

    private static string? CloseObjectWithoutValue(object top)
    {
        if (top is not List<KeyValuePair<string, JqValue>> members)
        {
            return "Unmatched '}'";
        }

        return members.Count != 0 ? "Expected another key-value pair" : null;
    }

    private static string? AppendElement(JqParserState state, List<JqValue> array)
    {
        array.Add(state.Next!);
        state.Next = null;
        return null;
    }

    private static string? SetMember(JqParserState state)
    {
        JqString key = (JqString)Pop(state);
        List<KeyValuePair<string, JqValue>> members = (List<KeyValuePair<string, JqValue>>)Top(state)!;
        members.Add(new KeyValuePair<string, JqValue>(key.Value, state.Next!));
        state.Next = null;
        return null;
    }

    private static object? Top(JqParserState state)
    {
        return state.Stack.Count == 0 ? null : state.Stack[^1];
    }

    private static object Pop(JqParserState state)
    {
        object top = state.Stack[^1];
        state.Stack.RemoveAt(state.Stack.Count - 1);
        return top;
    }
}
