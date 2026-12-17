using System.Runtime.InteropServices;
using System.Text;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Reading;

/// <summary>jv_parse.c's <c>check_literal</c>: a run of bytes outside strings becomes <c>true</c>, <c>false</c>, <c>null</c> or a number.</summary>
internal static class JqLiteralToken
{
    /// <summary>The keywords, with how many leading bytes make a token that keyword or an invalid literal (<c>nan</c> is a number, <c>nu</c> starts <c>null</c>).</summary>
    private static readonly (byte[] Text, int Prefix, JqValue Value)[] Keywords =
    [
        (Encoding.ASCII.GetBytes("true"), 1, JqValue.True),
        (Encoding.ASCII.GetBytes("false"), 1, JqValue.False),
        (Encoding.ASCII.GetBytes("null"), 2, JqValue.Null),
    ];

    public static string? Finish(JqParserState state)
    {
        if (state.Token.Count == 0)
        {
            return null;
        }

        string? error = Read(CollectionsMarshal.AsSpan(state.Token), out JqValue? value) ?? state.SetValue(value!);
        if (error is null)
        {
            state.Token.Clear();
        }

        return error;
    }

    private static string? Read(ReadOnlySpan<byte> token, out JqValue? value)
    {
        value = null;
        if (token[0] == (byte)'\'')
        {
            return "Invalid string literal; expected \", but got '";
        }

        int keyword = KeywordIndex(token);
        if (keyword >= 0)
        {
            value = token.SequenceEqual(Keywords[keyword].Text) ? Keywords[keyword].Value : null;
            return value is null ? "Invalid literal" : null;
        }

        value = ReadNumber(token);
        return value is null ? "Invalid numeric literal" : null;
    }

    private static int KeywordIndex(ReadOnlySpan<byte> token)
    {
        for (int index = 0; index < Keywords.Length; index++)
        {
            if (token.StartsWith(Keywords[index].Text.AsSpan(0, Keywords[index].Prefix)))
            {
                return index;
            }
        }

        return -1;
    }

    private static JqNumber? ReadNumber(ReadOnlySpan<byte> token)
    {
        return JqNumber.TryParseLiteral(token, out JqNumber? number) ? number : null;
    }
}
