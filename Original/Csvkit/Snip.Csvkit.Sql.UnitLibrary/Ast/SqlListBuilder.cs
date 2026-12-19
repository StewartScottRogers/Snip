namespace Snip.Csvkit.Sql.Ast;

/// <summary>Builds a <see cref="SqlList{T}"/> from a collection expression, such as <c>[first, second]</c>.</summary>
public static class SqlListBuilder
{
    /// <summary>Creates a list holding <paramref name="items"/> in order.</summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="items">The items.</param>
    /// <returns>The list.</returns>
    public static SqlList<T> Create<T>(ReadOnlySpan<T> items) => new(items.ToArray());
}
