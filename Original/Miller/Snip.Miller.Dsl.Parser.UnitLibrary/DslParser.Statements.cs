namespace Snip.Miller.Dsl.Parser;

/// <summary>The statements of the parser: assignments, bare booleans, pattern-action blocks and keyword statements.</summary>
public sealed partial class DslParser
{
    private static readonly HashSet<string> TypeDeclarations =
        ["kw_arr", "kw_bool", "kw_float", "kw_int", "kw_map", "kw_num", "kw_str", "kw_var", "kw_funct"];

    private static readonly HashSet<string> CompoundAssignmentOperators =
    [
        "op_or_equals", "op_xor_equals", "op_and_equals", "op_absent_coalesce_equals", "op_empty_coalesce_equals",
        "op_bit_or_equals", "op_bit_and_equals", "op_bit_xor_equals", "op_shift_left_equals", "op_shift_right_equals",
        "op_shift_right_unsigned_equals", "op_plus_equals", "op_dot_equals", "op_minus_equals", "op_star_equals",
        "op_slash_equals", "op_slash_slash_equals", "op_percent_equals", "op_pow_equals",
    ];

    private readonly Dictionary<string, (Func<DslNode> Parse, bool Braceful)> statementHandlers;

    private Dictionary<string, (Func<DslNode> Parse, bool Braceful)> BuildStatementHandlers()
    {
        return new Dictionary<string, (Func<DslNode>, bool)>(StringComparer.Ordinal)
        {
            ["kw_begin"] = (() => ParseKeywordBlock("BeginBlock"), true),
            ["kw_end"] = (() => ParseKeywordBlock("EndBlock"), true),
            ["kw_if"] = (ParseIfChain, true),
            ["kw_while"] = (ParseWhileLoop, true),
            ["kw_for"] = (ParseForLoop, true),
            ["kw_subr"] = (ParseSubroutineDefinition, true),
            ["kw_do"] = (ParseDoWhileLoop, false),
            ["kw_unset"] = (() => ParseKeywordWithArguments("Unset", required: true), false),
            ["kw_filter"] = (() => ParseKeywordWithRvalue("FilterStatement"), false),
            ["kw_emit1"] = (() => ParseKeywordWithRvalue("Emit1Statement"), false),
            ["kw_print"] = (() => ParseRedirectableOutput("PrintStatement"), false),
            ["kw_printn"] = (() => ParseRedirectableOutput("PrintnStatement"), false),
            ["kw_dump"] = (() => ParseRedirectableOutput("DumpStatement"), false),
            ["kw_eprint"] = (() => ParseKeywordWithArguments("EprintStatement", required: false), false),
            ["kw_eprintn"] = (() => ParseKeywordWithArguments("EprintnStatement", required: false), false),
            ["kw_edump"] = (() => ParseKeywordWithArguments("EdumpStatement", required: false), false),
            ["kw_tee"] = (ParseTeeStatement, false),
            ["kw_emit"] = (() => ParseEmitStatement("EmitStatement"), false),
            ["kw_emitp"] = (() => ParseEmitStatement("EmitPStatement"), false),
            ["kw_emitf"] = (() => ParseEmitStatement("EmitFStatement"), false),
            ["kw_break"] = (() => NodeOf("BreakStatement", tokens.Advance()), false),
            ["kw_continue"] = (() => NodeOf("ContinueStatement", tokens.Advance()), false),
            ["kw_return"] = (ParseReturnStatement, false),
            ["kw_call"] = (ParseSubroutineCallsite, false),
        };
    }

    /// <summary>Parses one statement into <paramref name="statements"/>.</summary>
    /// <returns>Whether the statement ends with a brace, so that no semicolon need follow it.</returns>
    private bool ParseStatement(List<DslNode> statements)
    {
        if (tokens.At("kw_func") && tokens.Peek(1).Type == "non_sigil_name")
        {
            statements.Add(ParseNamedFunctionDefinition());
            return true;
        }

        if (statementHandlers.TryGetValue(tokens.Current.Type, out (Func<DslNode> Parse, bool Braceful) handler))
        {
            statements.Add(handler.Parse());
            return handler.Braceful;
        }

        DslNode statement = ParseAssignmentOrBareBoolean(allowBareBoolean: true, allowCondBlock: true);
        statements.Add(statement);
        return statement.NodeType == "CondBlock";
    }

    /// <summary>
    /// Parses an Assignment, a CompoundAssignment or (when allowed) a BareBoolean or a CondBlock,
    /// which all start with an Lvalue or Rvalue.
    /// </summary>
    private DslNode ParseAssignmentOrBareBoolean(bool allowBareBoolean, bool allowCondBlock)
    {
        bool declared = AtTypeDeclaration();
        DslNode left = declared ? ParseTypedLocalVariable() : ParseRvalue();
        DslNode? assignment = TryParseAssignmentAfter(left);
        if (assignment is not null)
        {
            return assignment;
        }

        return declared || !allowBareBoolean ? throw Unexpected() : FinishBareBooleanOrCondBlock(left, allowCondBlock);
    }

    private DslNode FinishBareBooleanOrCondBlock(DslNode condition, bool allowCondBlock)
    {
        return allowCondBlock && tokens.At("lbrace")
            ? NodeTokenOf("CondBlock", condition, condition, ParseStatementBlockInBraces())
            : NodeTokenOf("BareBoolean", condition, condition);
    }

    /// <summary>Parses <c>= Rvalue</c> or a compound operator and Rvalue after <paramref name="left"/>, or returns null when neither follows.</summary>
    private DslNode? TryParseAssignmentAfter(DslNode left)
    {
        if (tokens.At("equals"))
        {
            return NodeOf("Assignment", tokens.Advance(), left, ParseRvalue());
        }

        if (!CompoundAssignmentOperators.Contains(tokens.Current.Type))
        {
            return null;
        }

        DslToken op = tokens.Advance();
        return NodeOf("CompoundAssignment", op, left, NodeOf(op.Type, op), ParseRvalue());
    }

    private bool AtTypeDeclaration()
    {
        string type = tokens.Current.Type;
        bool isFunctionCall = type is "kw_int" or "kw_float" && tokens.Peek(1).Type == "lparen";
        return TypeDeclarations.Contains(type) && !isFunctionCall;
    }

    private DslNode ParseTypedLocalVariable()
    {
        DslToken declaration = tokens.Advance();
        DslNode name = NodeOf("LocalVariable", tokens.Expect("non_sigil_name"));
        return NodeOf("TypedeclLocalVariable", declaration, NodeOf(declaration.Type, declaration), name);
    }

    private DslNode ParseKeywordBlock(string nodeType)
    {
        DslToken keyword = tokens.Advance();
        return NodeOf(nodeType, keyword, ParseStatementBlockInBraces());
    }

    private DslNode ParseKeywordWithRvalue(string nodeType)
    {
        DslToken keyword = tokens.Advance();
        return NodeOf(nodeType, keyword, ParseRvalue());
    }

    /// <summary>Parses a keyword followed by FcnArgs, whose arguments become the node's children.</summary>
    private DslNode ParseKeywordWithArguments(string nodeType, bool required)
    {
        DslToken keyword = tokens.Advance();
        IReadOnlyList<DslNode> arguments = required || AtRvalueStart() ? ParseFunctionArguments(null).Children : [];
        return new DslNode(nodeType, keyword.Type, keyword.Text, arguments);
    }

    private DslNode ParseReturnStatement()
    {
        DslToken keyword = tokens.Advance();
        return AtRvalueStart() ? NodeOf("ReturnStatement", keyword, ParseRvalue()) : NodeOf("ReturnStatement", keyword);
    }

    private DslNode ParseSubroutineCallsite()
    {
        tokens.Advance();
        DslToken name = tokens.Expect("non_sigil_name");
        tokens.Expect("lparen");
        IReadOnlyList<DslNode> arguments = tokens.At("rparen") ? [] : ParseFunctionArguments(null).Children;
        tokens.Expect("rparen");
        return new DslNode("SubroutineCallsite", name.Type, name.Text, arguments);
    }
}
