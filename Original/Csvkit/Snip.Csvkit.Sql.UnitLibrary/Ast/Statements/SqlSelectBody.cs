namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>The body of a SELECT: a <see cref="SqlSelectCore"/>, a <see cref="SqlValuesBody"/> or a <see cref="SqlCompoundSelect"/>.</summary>
public abstract record SqlSelectBody;
