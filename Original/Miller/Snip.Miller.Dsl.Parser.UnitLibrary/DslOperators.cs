namespace Snip.Miller.Dsl.Parser;

/// <summary>Miller's punctuation and operator tokens, matched longest first.</summary>
internal static class DslOperators
{
    private const int LongestOperator = 4;

    private static readonly Dictionary<string, string> TokenTypes = new(StringComparer.Ordinal)
    {
        ["="] = "equals",
        [";"] = "semicolon",
        ["["] = "lbrack",
        ["]"] = "rbrack",
        ["{"] = "lbrace",
        ["}"] = "rbrace",
        ["("] = "lparen",
        [")"] = "rparen",
        [","] = "comma",
        [":"] = "colon",
        ["?"] = "op_ternary",
        ["||"] = "op_logical_or",
        ["^^"] = "op_logical_xor",
        ["&&"] = "op_logical_and",
        ["=~"] = "op_eqtilde",
        ["!=~"] = "op_negtilde",
        ["=="] = "op_eqeq",
        ["!="] = "op_ne",
        ["<=>"] = "op_spaceship",
        [">"] = "op_gt",
        [">="] = "op_ge",
        ["<"] = "op_lt",
        ["<="] = "op_le",
        ["|"] = "op_bit_or",
        ["^"] = "op_bit_xor",
        ["&"] = "op_bit_and",
        ["<<"] = "op_shift_left",
        [">>"] = "op_shift_right",
        [">>>"] = "op_shift_right_unsigned",
        ["+"] = "op_plus",
        ["-"] = "op_minus",
        [".+"] = "op_dot_plus",
        [".-"] = "op_dot_minus",
        ["*"] = "op_star",
        ["/"] = "op_slash",
        ["//"] = "op_slash_slash",
        ["%"] = "op_percent",
        [".*"] = "op_dot_star",
        ["./"] = "op_dot_slash",
        [".//"] = "op_dot_slash_slash",
        ["."] = "op_dot",
        ["!"] = "op_bang",
        ["~"] = "op_tilde",
        ["??"] = "op_absent_coalesce",
        ["???"] = "op_empty_coalesce",
        ["**"] = "op_pow",
        ["||="] = "op_or_equals",
        ["^^="] = "op_xor_equals",
        ["&&="] = "op_and_equals",
        ["???="] = "op_empty_coalesce_equals",
        ["??="] = "op_absent_coalesce_equals",
        [">>>="] = "op_shift_right_unsigned_equals",
        [">>="] = "op_shift_right_equals",
        ["<<="] = "op_shift_left_equals",
        ["|="] = "op_bit_or_equals",
        ["&="] = "op_bit_and_equals",
        ["^="] = "op_bit_xor_equals",
        ["**="] = "op_pow_equals",
        ["//="] = "op_slash_slash_equals",
        ["/="] = "op_slash_equals",
        ["*="] = "op_star_equals",
        ["%="] = "op_percent_equals",
        ["+="] = "op_plus_equals",
        [".="] = "op_dot_equals",
        ["-="] = "op_minus_equals",
    };

    /// <summary>Matches the longest operator at <paramref name="start"/>.</summary>
    /// <param name="text">The program.</param>
    /// <param name="start">Where the operator would start.</param>
    /// <returns>The operator's token type and length, or a length of 0 when no operator starts there.</returns>
    public static (string Type, int Length) MatchLongest(string text, int start)
    {
        for (int length = Math.Min(LongestOperator, text.Length - start); length > 0; length--)
        {
            if (TokenTypes.TryGetValue(text.Substring(start, length), out string? type))
            {
                return (type, length);
            }
        }

        return (string.Empty, 0);
    }
}
