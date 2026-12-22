using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Lexing;

namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>
/// Parses SQLite expressions into the syntax tree by precedence climbing over the operator table of sqlite.org
/// <c>lang_expr.html</c> section 2, lowest first: <c>OR</c>; <c>AND</c>; prefix <c>NOT</c>; the equality level
/// (<c>= == != &lt;&gt; IS</c>, <c>BETWEEN IN LIKE GLOB REGEXP MATCH</c>, <c>ISNULL NOTNULL NOT NULL</c>);
/// <c>&lt; &lt;= &gt; &gt;=</c>; <c>&amp; | &lt;&lt; &gt;&gt;</c>; <c>+ -</c>; <c>* / %</c>; <c>|| -&gt; -&gt;&gt;</c>;
/// postfix <c>COLLATE</c>; prefix <c>- + ~</c>. Binary operators are left-associative. The statement parsers share one
/// cursor with it and call it for each expression they meet.
/// </summary>
public sealed class SqlExpressionParser
{
    private static readonly Dictionary<string, SqlBinaryOperator> OrOperators = new(StringComparer.Ordinal) { ["OR"] = SqlBinaryOperator.Or };

    private static readonly Dictionary<string, SqlBinaryOperator> AndOperators = new(StringComparer.Ordinal) { ["AND"] = SqlBinaryOperator.And };

    private static readonly Dictionary<string, SqlBinaryOperator> ComparisonOperators = new(StringComparer.Ordinal)
    {
        ["<"] = SqlBinaryOperator.Less,
        ["<="] = SqlBinaryOperator.LessOrEqual,
        [">"] = SqlBinaryOperator.Greater,
        [">="] = SqlBinaryOperator.GreaterOrEqual,
    };

    private static readonly Dictionary<string, SqlBinaryOperator> BitwiseOperators = new(StringComparer.Ordinal)
    {
        ["&"] = SqlBinaryOperator.BitwiseAnd,
        ["|"] = SqlBinaryOperator.BitwiseOr,
        ["<<"] = SqlBinaryOperator.ShiftLeft,
        [">>"] = SqlBinaryOperator.ShiftRight,
    };

    private static readonly Dictionary<string, SqlBinaryOperator> AdditiveOperators = new(StringComparer.Ordinal)
    {
        ["+"] = SqlBinaryOperator.Add,
        ["-"] = SqlBinaryOperator.Subtract,
    };

    private static readonly Dictionary<string, SqlBinaryOperator> MultiplicativeOperators = new(StringComparer.Ordinal)
    {
        ["*"] = SqlBinaryOperator.Multiply,
        ["/"] = SqlBinaryOperator.Divide,
        ["%"] = SqlBinaryOperator.Remainder,
    };

    private static readonly Dictionary<string, SqlBinaryOperator> ConcatenationOperators = new(StringComparer.Ordinal)
    {
        ["||"] = SqlBinaryOperator.Concatenate,
        ["->"] = SqlBinaryOperator.ExtractJson,
        ["->>"] = SqlBinaryOperator.ExtractValue,
    };

    private static readonly Dictionary<string, SqlUnaryOperator> PrefixOperators = new(StringComparer.Ordinal)
    {
        ["-"] = SqlUnaryOperator.Negate,
        ["+"] = SqlUnaryOperator.Positive,
        ["~"] = SqlUnaryOperator.BitwiseNot,
    };

    private readonly SqlEqualityLevelParser equalityLevel;

    private readonly SqlPrimaryParser primary;

    /// <summary>Creates a parser reading from <paramref name="cursor"/>.</summary>
    /// <param name="cursor">The cursor, shared with the statement parser that calls this one.</param>
    /// <param name="selectParser">Parses the SELECT of each subquery.</param>
    public SqlExpressionParser(SqlTokenCursor cursor, ISqlSelectParser selectParser)
    {
        ArgumentNullException.ThrowIfNull(cursor);
        ArgumentNullException.ThrowIfNull(selectParser);
        Cursor = cursor;
        SelectParser = selectParser;
        equalityLevel = new SqlEqualityLevelParser(this);
        primary = new SqlPrimaryParser(this);
    }

    /// <summary>The cursor the parser reads from.</summary>
    public SqlTokenCursor Cursor { get; }

    /// <summary>The parser of each subquery's SELECT.</summary>
    public ISqlSelectParser SelectParser { get; }

    /// <summary>Parses the whole of <paramref name="sql"/> as one expression.</summary>
    /// <param name="sql">The expression's text.</param>
    /// <param name="selectParser">Parses the SELECT of each subquery.</param>
    /// <returns>The expression's tree.</returns>
    /// <exception cref="SqlException">The text is not one expression: SQLite's error at the first token that does not fit.</exception>
    public static SqlExpression Parse(string sql, ISqlSelectParser selectParser)
    {
        return SqlDeepStack.Run(() => ParseWhole(new SqlExpressionParser(new SqlTokenCursor(sql), selectParser)));
    }

    /// <summary>Parses one expression at the cursor and leaves the cursor on the first token that cannot continue it.</summary>
    /// <returns>The expression's tree.</returns>
    /// <exception cref="SqlException">The expression is malformed: SQLite's error text.</exception>
    public SqlExpression ParseExpression() => ParseLeftAssociative(ParseAnd, OrOperators);

    /// <summary>Parses one or more expressions separated by commas.</summary>
    /// <returns>The expressions, in order.</returns>
    /// <exception cref="SqlException">An expression is malformed: SQLite's error text.</exception>
    public SqlList<SqlExpression> ParseExpressionList()
    {
        List<SqlExpression> expressions = [ParseExpression()];
        while (Cursor.TryTakeSymbol(","))
        {
            expressions.Add(ParseExpression());
        }

        return new SqlList<SqlExpression>(expressions);
    }

    /// <summary>Parses an ordering term: <c>expression [ASC|DESC] [NULLS FIRST|NULLS LAST]</c>.</summary>
    /// <returns>The term.</returns>
    /// <exception cref="SqlException">The term is malformed: SQLite's error text.</exception>
    public SqlOrderingTerm ParseOrderingTerm()
    {
        SqlExpression expression = ParseExpression();
        SqlSortDirection direction = ParseSortDirection();
        return new SqlOrderingTerm(expression, direction, ParseNullsOrder());
    }

    /// <summary>Takes an optional <c>ASC</c> or <c>DESC</c>, as after an ordering term or an indexed column.</summary>
    /// <returns><see cref="SqlSortDirection.Descending"/> for <c>DESC</c>; otherwise <see cref="SqlSortDirection.Ascending"/>.</returns>
    public SqlSortDirection ParseSortDirection()
    {
        if (Cursor.TryTakeKeyword("DESC"))
        {
            return SqlSortDirection.Descending;
        }

        Cursor.TryTakeKeyword("ASC");
        return SqlSortDirection.Ascending;
    }

    /// <summary>
    /// Parses a type name, as in <c>CAST(x AS type-name)</c> and a column definition: zero or more names, then
    /// optionally one or two signed numbers in parentheses (sqlite.org <c>syntax/type-name.html</c>).
    /// </summary>
    /// <param name="endingKeywords">
    /// Keywords that end the type name even though they could stand as a name, such as <c>GENERATED</c> before a column
    /// constraint; empty for CAST.
    /// </param>
    /// <returns>The type name exactly as written, from its first token to its last, or empty when there is none.</returns>
    /// <exception cref="SqlException">The parenthesized size is malformed: SQLite's syntax error.</exception>
    public string ParseTypeName(IReadOnlySet<string> endingKeywords) => SqlTypeNameParser.Parse(Cursor, endingKeywords);

    /// <summary>Holds a new node to the limits on nesting (<see cref="SqlNestingLimits"/>).</summary>
    internal TExpression Measure<TExpression>(TExpression expression)
        where TExpression : SqlExpression => Cursor.Nesting.Measure(expression);

    /// <summary>The equality level and above, the operand of a prefix <c>NOT</c> and the bounds of <c>BETWEEN</c>.</summary>
    internal SqlExpression ParseEquality() => equalityLevel.Parse();

    /// <summary>The comparison level and above: the right operand of each equality-level operator.</summary>
    internal SqlExpression ParseComparison() => ParseLeftAssociative(ParseBitwise, ComparisonOperators);

    private SqlExpression ParseAnd() => ParseLeftAssociative(ParseEquality, AndOperators);

    private SqlExpression ParseBitwise() => ParseLeftAssociative(ParseAdditive, BitwiseOperators);

    private SqlExpression ParseAdditive() => ParseLeftAssociative(ParseMultiplicative, AdditiveOperators);

    private SqlExpression ParseMultiplicative() => ParseLeftAssociative(ParseConcatenation, MultiplicativeOperators);

    private SqlExpression ParseConcatenation() => ParseLeftAssociative(ParseCollate, ConcatenationOperators);

    /// <summary>A prefix-level operand followed by any number of postfix <c>COLLATE name</c>.</summary>
    private SqlExpression ParseCollate()
    {
        SqlExpression expression = ParsePrefixOperand();
        while (Cursor.TryTakeKeyword("COLLATE"))
        {
            expression = Measure(new SqlCollateExpression(expression, SqlTypeNameParser.TakeNameOrString(Cursor)));
        }

        return expression;
    }

    /// <summary>
    /// <c>- + ~</c> bind tightest and take a prefix-level operand; a <c>NOT</c> met here takes the equality level as its
    /// operand, so <c>- NOT 0 = 1</c> is <c>-(NOT (0 = 1))</c> (observed: -1).
    /// </summary>
    private SqlExpression ParsePrefix()
    {
        SqlToken token = Cursor.Current;
        if (token.Kind == SqlTokenKind.Operator && PrefixOperators.TryGetValue(token.Text, out SqlUnaryOperator prefix))
        {
            Cursor.Advance();
            return Measure(new SqlUnaryExpression(prefix, ParsePrefixOperand()));
        }

        if (Cursor.TryTakeKeyword("NOT"))
        {
            return Measure(new SqlUnaryExpression(SqlUnaryOperator.Not, ParseEquality()));
        }

        return primary.Parse();
    }

    private static SqlExpression ParseWhole(SqlExpressionParser parser)
    {
        SqlExpression expression = parser.ParseExpression();
        if (parser.Cursor.Current.Kind != SqlTokenKind.EndOfInput)
        {
            throw parser.Cursor.SyntaxError();
        }

        return expression;
    }

    // Every way one expression can stand inside another passes here, so this opens the level.
    private SqlExpression ParsePrefixOperand()
    {
        Cursor.Nesting.Open();
        SqlExpression operand = ParsePrefix();
        Cursor.Nesting.Close();
        return operand;
    }

    private SqlExpression ParseLeftAssociative(Func<SqlExpression> parseOperand, Dictionary<string, SqlBinaryOperator> operators)
    {
        SqlExpression left = parseOperand();
        while (TryTakeOperator(operators, out SqlBinaryOperator binary))
        {
            left = Measure(new SqlBinaryExpression(binary, left, parseOperand()));
        }

        return left;
    }

    private bool TryTakeOperator(Dictionary<string, SqlBinaryOperator> operators, out SqlBinaryOperator binary)
    {
        SqlToken token = Cursor.Current;
        if (token.Kind is SqlTokenKind.Operator or SqlTokenKind.Keyword && operators.TryGetValue(token.Value, out binary))
        {
            Cursor.Advance();
            return true;
        }

        binary = default;
        return false;
    }


    private SqlNullsOrder ParseNullsOrder()
    {
        if (!Cursor.TryTakeKeyword("NULLS"))
        {
            return SqlNullsOrder.Default;
        }

        if (Cursor.TryTakeKeyword("FIRST"))
        {
            return SqlNullsOrder.First;
        }

        Cursor.ExpectKeyword("LAST");
        return SqlNullsOrder.Last;
    }
}
