namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// Parses a Miller 6.24.0 DSL program (the text given to <c>put</c> and <c>filter</c>) into a
/// syntax tree shaped as Miller's own AST. A recursive-descent translation of Miller's grammar,
/// pkg/parsing/mlr.bnf, with its precedence and associativity.
/// </summary>
public sealed partial class DslParser
{
    private const string Block = "block";

    private readonly DslTokenStream tokens;

    private DslParser(string program)
    {
        tokens = new DslTokenStream(new DslLexer(program));
        expressionHandlers = BuildExpressionHandlers();
        statementHandlers = BuildStatementHandlers();
    }

    /// <summary>Parses <paramref name="program"/> into its syntax tree.</summary>
    /// <param name="program">The DSL program.</param>
    /// <returns>The root node, a <c>StatementBlock</c>.</returns>
    /// <exception cref="DslParseException">The program does not parse; the message is mlr's.</exception>
    public static DslNode Parse(string program)
    {
        ArgumentNullException.ThrowIfNull(program);
        return new DslParser(program).ParseStatementBlock(DslToken.EndOfInputType);
    }

    private static DslNode NodeOf(string nodeType, DslToken token, params DslNode[] children)
    {
        return new DslNode(nodeType, token.Type, token.Text, children, token.Line, token.Column);
    }

    private static DslNode NodeOf(string nodeType, DslToken token, IReadOnlyList<DslNode> children)
    {
        return new DslNode(nodeType, token.Type, token.Text, children, token.Line, token.Column);
    }

    private static DslNode LiteralNode(string literal, string nodeType, IReadOnlyList<DslNode> children)
    {
        return new DslNode(nodeType, literal, literal, children);
    }

    private static DslNode NodeTokenOf(string nodeType, DslNode tokenSource, params DslNode[] children)
    {
        return new DslNode(nodeType, tokenSource.TokenType, tokenSource.TokenText, children, tokenSource.Line, tokenSource.Column);
    }

    private DslParseException Unexpected()
    {
        return DslParseException.ForUnexpected(tokens.Current);
    }

    private DslNode ParseStatementBlock(string terminator)
    {
        List<DslNode> statements = [];
        while (true)
        {
            while (tokens.Accept("semicolon"))
            {
            }

            if (tokens.At(terminator))
            {
                return LiteralNode(Block, "StatementBlock", statements);
            }

            bool braceful = ParseStatement(statements);
            if (!braceful && !tokens.Accept("semicolon") && !tokens.At(terminator))
            {
                throw Unexpected();
            }
        }
    }

    private DslNode ParseStatementBlockInBraces()
    {
        tokens.Expect("lbrace");
        DslNode block = DslCallStack.Run(this, static parser => parser.ParseStatementBlock("rbrace"));
        tokens.Expect("rbrace");
        return NodeTokenOf("StatementBlockInBraces", block, block);
    }
}
