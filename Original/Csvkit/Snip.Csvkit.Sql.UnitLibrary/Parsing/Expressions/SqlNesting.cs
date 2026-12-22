namespace Snip.Csvkit.Sql.Parsing.Expressions;

/// <summary>How deep one parsed expression or SELECT nests.</summary>
/// <param name="Height">The height of its tree as SQLite counts it; 1 for a literal.</param>
/// <param name="Enclosed">The greatest <see cref="TreeDepth"/> of an expression in a subquery inside it, or 0.</param>
/// <param name="Levels">Its height as this library recurses over it: every node counts, subqueries included.</param>
/// <param name="IsConstant">Whether it reads no column and holds no subquery.</param>
internal readonly record struct SqlNesting(int Height, int Enclosed, int Levels, bool IsConstant)
{
    /// <summary>What SQLite holds to its limit: this tree's height and those of the trees nested in its subqueries.</summary>
    internal int TreeDepth => Height + Enclosed;
}
