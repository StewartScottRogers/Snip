namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>
/// A function call: <c>name([DISTINCT|ALL] arguments [ORDER BY ...]) [FILTER (WHERE condition)]</c> or
/// <c>name(*)</c> (sqlite.org <c>lang_expr.html</c> section 15, <c>lang_aggfunc.html</c>). Whether the function exists
/// and takes that many arguments is the evaluator's question.
/// </summary>
/// <param name="Name">The function's name, without quotes, in the case it was written.</param>
/// <param name="IsDistinct">True for <c>DISTINCT</c>.</param>
/// <param name="IsStar">True for <c>name(*)</c>, whose arguments are empty.</param>
/// <param name="Arguments">The arguments, in order.</param>
/// <param name="OrderBy">An aggregate's <c>ORDER BY</c> terms inside the parentheses, or empty.</param>
/// <param name="Filter">The <c>FILTER (WHERE ...)</c> condition, or null.</param>
public sealed record SqlFunctionCallExpression(string Name, bool IsDistinct, bool IsStar, SqlList<SqlExpression> Arguments, SqlList<SqlOrderingTerm> OrderBy, SqlExpression? Filter) : SqlExpression;
