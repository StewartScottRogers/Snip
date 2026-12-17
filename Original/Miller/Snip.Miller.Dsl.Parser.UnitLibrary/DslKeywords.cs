namespace Snip.Miller.Dsl.Parser;

/// <summary>The words Miller's lexer reads as keywords, context variables, constants and word literals.</summary>
internal static class DslKeywords
{
    private static readonly Dictionary<string, string> TokenTypes = BuildTokenTypes();

    /// <summary>The token type of a name: its keyword's type, or <c>non_sigil_name</c>.</summary>
    /// <param name="name">The name as written.</param>
    /// <returns>The token type.</returns>
    public static string TokenTypeOf(string name)
    {
        return TokenTypes.GetValueOrDefault(name, "non_sigil_name");
    }

    private static Dictionary<string, string> BuildTokenTypes()
    {
        Dictionary<string, string> types = new(StringComparer.Ordinal);
        string[] keywords =
        [
            "unset", "filter", "print", "printn", "eprint", "eprintn", "dump", "edump", "tee", "emit1", "emit",
            "emitp", "emitf", "begin", "end", "if", "elif", "else", "for", "in", "while", "do", "break",
            "continue", "return", "call", "func", "subr", "arr", "bool", "float", "int", "map", "num", "str",
            "var", "funct", "stdout", "stderr",
        ];
        foreach (string keyword in keywords)
        {
            types[keyword] = "kw_" + keyword;
        }

        foreach (string context in new[] { "IPS", "IFS", "IRS", "OPS", "OFS", "ORS", "FLATSEP", "NF", "NR", "FNR", "FILENAME", "FILENUM" })
        {
            types[context] = "ctx_" + context;
        }

        types["ENV"] = "kw_env";
        types["true"] = "literal_true";
        types["false"] = "literal_false";
        types["null"] = "null_literal";
        types["Inf"] = "inf_literal";
        types["NaN"] = "nan_literal";
        types["M_PI"] = "const_M_PI";
        types["M_E"] = "const_M_E";
        return types;
    }
}
