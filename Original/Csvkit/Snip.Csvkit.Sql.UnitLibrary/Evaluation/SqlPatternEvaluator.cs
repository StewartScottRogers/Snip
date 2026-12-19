using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// <c>x [NOT] LIKE y [ESCAPE z]</c>, <c>GLOB</c>, <c>REGEXP</c> and <c>MATCH</c> (sqlite.org <c>lang_expr.html</c>
/// section 5). LIKE and GLOB match the operands' text (<see cref="SqlLikePattern"/>, <see cref="SqlGlobPattern"/>) and are
/// NULL when any operand is NULL. <c>X REGEXP Y</c> calls <c>regexp(Y, X)</c> and <c>X MATCH Y</c> calls
/// <c>match(Y, X)</c> when the registry has them. Messages observed from sqlite3 3.50.4: an ESCAPE that is not one
/// character is <c>ESCAPE expression must be a single character</c>, even when another operand is NULL; GLOB with ESCAPE
/// is <c>wrong number of arguments to function GLOB()</c>, and REGEXP with a registered regexp() taking no third
/// argument <c>... function REGEXP()</c>; MATCH with no function is
/// <c>unable to use function MATCH in the requested context</c>. REGEXP with no function is
/// <c>no such function: REGEXP</c> (the shell names a function after the operator as written, and CPython's
/// <c>sqlite3</c> registers no regexp(); the shell defines one, so this text is inferred, not observed). The syntax tree
/// keeps no operator spelling, so messages name the operator in upper case: SQLite would echo <c>glob</c> as written.
/// </summary>
internal sealed class SqlPatternEvaluator(SqlExpressionEvaluator evaluator, SqlFunctionCallEvaluator functions)
{
    /// <summary>The pattern test's value: 1, 0 or NULL.</summary>
    internal SqlValue Evaluate(SqlPatternExpression pattern, ISqlEvaluationScope scope)
    {
        bool? matched = pattern.Operator switch
        {
            SqlPatternOperator.Like => Like(pattern, scope),
            SqlPatternOperator.Glob => Glob(pattern, scope),
            SqlPatternOperator.Regexp => CallFunction("regexp", "REGEXP", pattern, scope, "no such function: REGEXP"),
            _ => CallFunction("match", "MATCH", pattern, scope, "unable to use function MATCH in the requested context"),
        };
        return SqlTruth.ToValue(pattern.IsNegated ? SqlTruth.Not(matched) : matched);
    }

    private static int? EscapeCharacter(SqlValue escape)
    {
        if (escape.IsNull)
        {
            return null;
        }

        int[] characters = SqlPatternCharacters.Of(SqlCast.ToText(escape).Text);
        return characters.Length == 1 ? characters[0] : throw new SqlException("ESCAPE expression must be a single character");
    }

    private static string TextOf(SqlValue value) => SqlCast.ToText(value).Text;

    private bool? Like(SqlPatternExpression pattern, ISqlEvaluationScope scope)
    {
        SqlValue operand = evaluator.Evaluate(pattern.Operand, scope);
        SqlValue patternValue = evaluator.Evaluate(pattern.Pattern, scope);
        SqlValue escape = pattern.Escape is null ? SqlValue.Null : evaluator.Evaluate(pattern.Escape, scope);
        int? escapeCharacter = EscapeCharacter(escape);
        if (operand.IsNull || patternValue.IsNull || (pattern.Escape is not null && escape.IsNull))
        {
            return null;
        }

        return SqlLikePattern.IsMatch(TextOf(operand), TextOf(patternValue), escapeCharacter);
    }

    private bool? Glob(SqlPatternExpression pattern, ISqlEvaluationScope scope)
    {
        if (pattern.Escape is not null)
        {
            throw new SqlException("wrong number of arguments to function GLOB()");
        }

        SqlValue operand = evaluator.Evaluate(pattern.Operand, scope);
        SqlValue patternValue = evaluator.Evaluate(pattern.Pattern, scope);
        return operand.IsNull || patternValue.IsNull ? null : SqlGlobPattern.IsMatch(TextOf(operand), TextOf(patternValue));
    }

    private bool? CallFunction(string name, string operatorName, SqlPatternExpression pattern, ISqlEvaluationScope scope, string unknownMessage)
    {
        List<SqlValue> arguments = [evaluator.Evaluate(pattern.Pattern, scope), evaluator.Evaluate(pattern.Operand, scope)];
        if (pattern.Escape is not null)
        {
            arguments.Add(evaluator.Evaluate(pattern.Escape, scope));
        }

        return SqlTruth.IsTrue(functions.Invoke(name, operatorName, arguments, unknownMessage));
    }
}
