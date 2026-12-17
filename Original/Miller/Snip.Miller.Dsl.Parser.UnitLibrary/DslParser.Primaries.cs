namespace Snip.Miller.Dsl.Parser;

/// <summary>The primaries of the parser: Miller's MlrvalOrFunction, with indexing and slicing after it.</summary>
public sealed partial class DslParser
{
    private static readonly Dictionary<string, string> LeafNodeTypes = BuildLeafNodeTypes();

    /// <summary>The slice node types, indexed by 1 when the low bound is given plus 2 when the high bound is.</summary>
    private static readonly string[] SliceNodeTypes = ["ArraySliceFull", "ArraySliceLoOnly", "ArraySliceHiOnly", "ArraySliceLoHi"];

    private readonly Dictionary<string, Func<DslNode>> expressionHandlers;

    private static Dictionary<string, string> BuildLeafNodeTypes()
    {
        Dictionary<string, string> types = new(StringComparer.Ordinal)
        {
            ["field_name"] = "DirectFieldValue",
            ["braced_field_name"] = "BracedFieldValue",
            ["full_srec"] = "FullSrec",
            ["oosvar_name"] = "DirectOosvarValue",
            ["braced_oosvar_name"] = "BracedOosvarValue",
            ["full_oosvar"] = "FullOosvar",
            ["ctx_FILENUM"] = "ContextVariable",
            ["const_M_PI"] = "Constant",
            ["const_M_E"] = "Constant",
            ["literal_true"] = "bool_literal",
            ["literal_false"] = "bool_literal",
            ["panic"] = "Panic",
        };

        // Miller's grammar gives these no node type of their own, so each node takes its token's type.
        string[] selfTyped =
        [
            "ctx_IPS", "ctx_IFS", "ctx_IRS", "ctx_OPS", "ctx_OFS", "ctx_ORS", "ctx_FLATSEP", "ctx_NF", "ctx_NR",
            "ctx_FNR", "ctx_FILENAME", "int_literal", "float_literal", "bytes_literal", "null_literal",
        ];
        foreach (string type in selfTyped)
        {
            types[type] = type;
        }

        return types;
    }

    private Dictionary<string, Func<DslNode>> BuildExpressionHandlers()
    {
        return new Dictionary<string, Func<DslNode>>(StringComparer.Ordinal)
        {
            ["dollar_lbrack"] = () => ParseIndirect("$[]", "IndirectFieldValue"),
            ["at_lbrack"] = () => ParseIndirect("@[]", "IndirectOosvarValue"),
            ["kw_env"] = ParseEnvironmentVariable,
            ["non_sigil_name"] = ParseLocalVariableOrCall,
            ["kw_int"] = ParseFunctionCallsite,
            ["kw_float"] = ParseFunctionCallsite,
            ["string_literal"] = ParseStringLiteral,
            ["lbrack"] = ParseArrayLiteral,
            ["lbrace"] = ParseMapLiteral,
            ["kw_func"] = ParseUnnamedFunctionDefinition,
        };
    }

    private DslNode ParseMlrvalOrFunction()
    {
        string type = tokens.Current.Type;
        DslNode primary;
        if (LeafNodeTypes.TryGetValue(type, out string? nodeType))
        {
            primary = NodeOf(nodeType, tokens.Advance());
        }
        else
        {
            primary = expressionHandlers.TryGetValue(type, out Func<DslNode>? handler) ? handler() : throw Unexpected();
        }

        while (tokens.At("lbrack"))
        {
            primary = ParseIndexOrSlice(primary);
        }

        return primary;
    }

    private DslNode ParseIndexOrSlice(DslNode indexed)
    {
        tokens.Advance();
        DslNode? low = tokens.At("colon") ? null : ParseRvalue();
        if (!tokens.Accept("colon"))
        {
            tokens.Expect("rbrack");
            return LiteralNode("[]", "ArrayOrMapIndexAccess", [indexed, low!]);
        }

        return ParseSliceAfterColon(indexed, low);
    }

    private DslNode ParseSliceAfterColon(DslNode indexed, DslNode? low)
    {
        DslNode? high = tokens.At("rbrack") ? null : ParseRvalue();
        tokens.Expect("rbrack");
        int form = (low is null ? 0 : 1) + (high is null ? 0 : 2);
        DslNode[] children = new[] { indexed, low, high }.OfType<DslNode>().ToArray();
        return LiteralNode("[]", SliceNodeTypes[form], children);
    }

    private DslNode ParseIndirect(string literal, string nodeType)
    {
        tokens.Advance();
        DslNode name = ParseRvalue();
        tokens.Expect("rbrack");
        return LiteralNode(literal, nodeType, [name]);
    }

    private DslNode ParseEnvironmentVariable()
    {
        DslToken env = tokens.Advance();
        if (tokens.Accept("lbrack"))
        {
            DslNode name = ParseRvalue();
            tokens.Expect("rbrack");
            return NodeOf("EnvironmentVariable", env, name);
        }

        tokens.Expect("op_dot");
        DslToken bareName = tokens.Expect("non_sigil_name");
        return NodeOf("EnvironmentVariable", env, NodeOf("non_sigil_name", bareName));
    }

    private DslNode ParseLocalVariableOrCall()
    {
        return tokens.Peek(1).Type == "lparen" ? ParseFunctionCallsite() : NodeOf("LocalVariable", tokens.Advance());
    }

    private DslNode ParseFunctionCallsite()
    {
        DslToken name = tokens.Advance();
        tokens.Expect("lparen");
        if (tokens.Accept("rparen"))
        {
            return NodeOf("FunctionCallsite", name);
        }

        DslNode arguments = ParseFunctionArguments(null);
        tokens.Expect("rparen");
        return new DslNode("FunctionCallsite", name.Type, name.Text, arguments.Children);
    }

    private DslNode ParseStringLiteral()
    {
        DslNode literal = NodeOf("string_literal", tokens.Advance());
        if (!tokens.Accept("non_sigil_name"))
        {
            return literal;
        }

        return NodeTokenOf("RegexCaseInsensitive", literal, literal);
    }

    private DslNode ParseArrayLiteral()
    {
        tokens.Advance();
        List<DslNode> elements = [];
        while (!tokens.Accept("rbrack"))
        {
            elements.Add(ParseRvalue());
            if (!tokens.Accept("comma"))
            {
                tokens.Expect("rbrack");
                break;
            }
        }

        return LiteralNode("[]", "ArrayLiteral", elements);
    }

    private DslNode ParseMapLiteral()
    {
        tokens.Advance();
        List<DslNode> pairs = [];
        while (!tokens.Accept("rbrace"))
        {
            DslNode key = ParseRvalue();
            DslToken colon = tokens.Expect("colon");
            pairs.Add(NodeOf("MapLiteralKeyValuePair", colon, key, ParseRvalue()));
            if (!tokens.Accept("comma"))
            {
                tokens.Expect("rbrace");
                break;
            }
        }

        return LiteralNode("{}", "MapLiteral", pairs);
    }

    private DslNode ParseUnnamedFunctionDefinition()
    {
        DslToken func = tokens.Advance();
        return NodeOf("UnnamedFunctionDefinition", func, ParseFunctionSignatureAndBody(allowReturnType: true));
    }
}
