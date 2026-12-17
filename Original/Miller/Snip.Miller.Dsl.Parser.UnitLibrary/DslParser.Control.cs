namespace Snip.Miller.Dsl.Parser;

/// <summary>The control-flow and definition statements of the parser: if, loops, func and subr.</summary>
public sealed partial class DslParser
{
    private DslNode ParseConditionInParentheses()
    {
        tokens.Expect("lparen");
        DslNode condition = ParseRvalue();
        tokens.Expect("rparen");
        return condition;
    }

    private DslNode ParseIfChain()
    {
        List<DslNode> items = [NodeOf("IfItem", tokens.Advance(), ParseConditionInParentheses(), ParseStatementBlockInBraces())];
        while (tokens.At("kw_elif") || tokens.At("kw_else"))
        {
            DslToken keyword = tokens.Advance();
            items.Add(keyword.Type == "kw_elif"
                ? NodeOf("IfItem", keyword, ParseConditionInParentheses(), ParseStatementBlockInBraces())
                : NodeOf("IfItem", keyword, ParseStatementBlockInBraces()));
        }

        return LiteralNode("if_chain", "IfChain", items);
    }

    private DslNode ParseWhileLoop()
    {
        DslToken keyword = tokens.Advance();
        DslNode condition = ParseConditionInParentheses();
        return NodeOf("WhileLoop", keyword, condition, ParseStatementBlockInBraces());
    }

    private DslNode ParseDoWhileLoop()
    {
        DslToken keyword = tokens.Advance();
        DslNode body = ParseStatementBlockInBraces();
        tokens.Expect("kw_while");
        return NodeOf("DoWhileLoop", keyword, body, ParseConditionInParentheses());
    }

    /// <summary>Parses the four for-loop forms, telling them apart by the tokens after <c>for (</c>.</summary>
    private DslNode ParseForLoop()
    {
        DslToken keyword = tokens.Advance();
        tokens.Expect("lparen");
        if (AtMultivariableForHeader())
        {
            return ParseForLoopMultivariable(keyword);
        }

        string second = tokens.Peek(1).Type;
        if (tokens.At("non_sigil_name") && second is "kw_in" or "comma")
        {
            return ParseForLoopKeyed(keyword, second == "comma");
        }

        return ParseTripleForLoop(keyword);
    }

    /// <summary>Whether the header opens <c>((name,</c>, which only the multivariable form allows.</summary>
    private bool AtMultivariableForHeader()
    {
        return tokens.At("lparen") && tokens.Peek(1).Type == "non_sigil_name" && tokens.Peek(2).Type == "comma";
    }

    private DslNode ParseLocalVariable()
    {
        return NodeOf("LocalVariable", tokens.Expect("non_sigil_name"));
    }

    private DslNode ParseForLoopKeyed(DslToken keyword, bool twoVariables)
    {
        List<DslNode> children = [ParseLocalVariable()];
        if (twoVariables)
        {
            tokens.Advance();
            children.Add(ParseLocalVariable());
        }

        return FinishForLoop(keyword, twoVariables ? "ForLoopTwoVariable" : "ForLoopOneVariable", children);
    }

    private DslNode ParseForLoopMultivariable(DslToken keyword)
    {
        tokens.Advance();
        List<DslNode> keys = [ParseLocalVariable()];
        while (tokens.Accept("comma"))
        {
            keys.Add(ParseLocalVariable());
        }

        tokens.Expect("rparen");
        tokens.Expect("comma");
        return FinishForLoop(keyword, "ForLoopMultivariable", [LiteralNode("multi_index", "MultiIndex", keys), ParseLocalVariable()]);
    }

    private DslNode FinishForLoop(DslToken keyword, string nodeType, List<DslNode> children)
    {
        tokens.Expect("kw_in");
        children.Add(ParseRvalue());
        tokens.Expect("rparen");
        children.Add(ParseStatementBlockInBraces());
        return NodeOf(nodeType, keyword, children);
    }

    private DslNode ParseTripleForLoop(DslToken keyword)
    {
        DslNode start = ParseTripleForPart("semicolon", allowBareBoolean: false);
        tokens.Advance();
        DslNode continuation = ParseTripleForPart("semicolon", allowBareBoolean: true);
        tokens.Advance();
        DslNode update = ParseTripleForPart("rparen", allowBareBoolean: false);
        tokens.Advance();
        return NodeOf("TripleForLoop", keyword, start, continuation, update, ParseStatementBlockInBraces());
    }

    /// <summary>Parses one part of a triple-for header up to (not past) <paramref name="terminator"/>.</summary>
    private DslNode ParseTripleForPart(string terminator, bool allowBareBoolean)
    {
        List<DslNode> statements = [];
        if (!tokens.At(terminator))
        {
            do
            {
                statements.Add(ParseAssignmentOrBareBoolean(allowBareBoolean, allowCondBlock: false));
            }
            while (tokens.Accept("comma"));

            if (!tokens.At(terminator))
            {
                throw Unexpected();
            }
        }

        return LiteralNode(Block, "StatementBlock", statements);
    }

    private DslNode ParseNamedFunctionDefinition()
    {
        tokens.Advance();
        DslToken name = tokens.Advance();
        return NodeOf("NamedFunctionDefinition", name, ParseFunctionSignatureAndBody(allowReturnType: true));
    }

    private DslNode ParseSubroutineDefinition()
    {
        tokens.Advance();
        DslToken name = tokens.Expect("non_sigil_name");
        return NodeOf("SubroutineDefinition", name, ParseFunctionSignatureAndBody(allowReturnType: false));
    }

    /// <summary>Parses the parameter list, the optional <c>: type</c> and the body of a func or subr.</summary>
    private DslNode[] ParseFunctionSignatureAndBody(bool allowReturnType)
    {
        List<DslNode> parts = [ParseParameterList()];
        if (allowReturnType && tokens.Accept("colon"))
        {
            parts.Add(ParseTypeDeclaration());
        }

        parts.Add(ParseStatementBlockInBraces());
        return [.. parts];
    }

    private DslNode ParseTypeDeclaration()
    {
        return TypeDeclarations.Contains(tokens.Current.Type) ? NodeOf(tokens.Current.Type, tokens.Advance()) : throw Unexpected();
    }

    private DslNode ParseParameterList()
    {
        tokens.Expect("lparen");
        if (tokens.Accept("rparen"))
        {
            return LiteralNode("params", "ParameterList", []);
        }

        List<DslNode> parameters = [];
        do
        {
            parameters.Add(ParseParameter());
        }
        while (tokens.Accept("comma") && !tokens.At("rparen"));

        tokens.Expect("rparen");
        return LiteralNode("params", "ParameterList", [LiteralNode("params", "ParameterList", parameters)]);
    }

    private DslNode ParseParameter()
    {
        if (!TypeDeclarations.Contains(tokens.Current.Type))
        {
            DslNode name = ParseLocalVariable();
            return NodeTokenOf("Parameter", name, name);
        }

        DslToken declaration = tokens.Advance();
        return NodeOf("Parameter", declaration, NodeOf(declaration.Type, declaration), ParseLocalVariable());
    }
}
