using System.Collections;
using System.Runtime.CompilerServices;

namespace Snip.Csvkit.Sql.Ast;

/// <summary>
/// An immutable list of syntax tree parts that compares by its items in order, so a record holding one compares by
/// value. Write one as a collection expression: <c>[first, second]</c>.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
[CollectionBuilder(typeof(SqlListBuilder), nameof(SqlListBuilder.Create))]
public sealed class SqlList<T> : IReadOnlyList<T>, IEquatable<SqlList<T>>
{
    private readonly T[] items;

    /// <summary>Creates a list holding a copy of <paramref name="items"/>, in order.</summary>
    /// <param name="items">The items.</param>
    public SqlList(IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        this.items = [.. items];
    }

    /// <summary>The number of items.</summary>
    public int Count => items.Length;

    /// <summary>The item at <paramref name="index"/>.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The item.</returns>
    public T this[int index] => items[index];

    /// <summary>True when <paramref name="other"/> holds equal items in the same order.</summary>
    /// <param name="other">The other list.</param>
    /// <returns>Whether the lists are equal.</returns>
    public bool Equals(SqlList<T>? other) => other is not null && items.SequenceEqual(other.items);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as SqlList<T>);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        HashCode hash = default;
        foreach (T item in items)
        {
            hash.Add(item);
        }

        return hash.ToHashCode();
    }

    /// <summary>The items in square brackets, separated by commas, as a record prints its members.</summary>
    /// <returns>The text.</returns>
    public override string ToString() => $"[{string.Join(", ", items)}]";

    /// <inheritdoc/>
    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)items).GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
