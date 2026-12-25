using System.Collections;
using System.Diagnostics.CodeAnalysis;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Execution.Statements;

/// <summary>Gives 1 for every parameter and counts how often one is read: once for each row that a condition naming one is evaluated for.</summary>
internal sealed class CountingParameters : IReadOnlyDictionary<string, SqlValue>
{
    internal int Reads { get; private set; }

    public IEnumerable<string> Keys => [];

    public IEnumerable<SqlValue> Values => [];

    public int Count => 0;

    public SqlValue this[string key] => SqlValue.FromInteger(1);

    public bool ContainsKey(string key) => true;

    public bool TryGetValue(string key, [MaybeNullWhen(false)] out SqlValue value)
    {
        Reads++;
        value = SqlValue.FromInteger(1);
        return true;
    }

    public IEnumerator<KeyValuePair<string, SqlValue>> GetEnumerator() => Enumerable.Empty<KeyValuePair<string, SqlValue>>().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
