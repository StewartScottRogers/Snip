using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The rows' keys under a UNIQUE or non-INTEGER PRIMARY KEY constraint, or a UNIQUE index, hashed so a conflict is found
/// without a scan. Keys are equal as <see cref="SqlValueComparer"/> finds them under each term's collation; a key with a
/// NULL term, or of a row a partial index's WHERE leaves out, is not kept and conflicts with nothing
/// (<c>lang_createtable.html</c> 3.6, <c>partialindex.html</c>).
/// </summary>
/// <param name="label">What <c>UNIQUE constraint failed: label</c> names it by.</param>
/// <param name="collations">Each term's collation.</param>
/// <param name="onConflict">The constraint's own ON CONFLICT, or null.</param>
/// <param name="keyOf">A row's key from its rowid and values, or null when it has none.</param>
internal sealed class SqlUniqueIndex(
    string label,
    IReadOnlyList<SqlCollation> collations,
    SqlConflictResolution? onConflict,
    Func<long, IReadOnlyList<SqlValue>, SqlValue[]?> keyOf)
{
    private readonly Dictionary<long, SqlValue[]> keysByRowId = [];
    private readonly Dictionary<int, List<long>> rowIdsByHash = [];

    /// <summary>What <c>UNIQUE constraint failed: label</c> names it by.</summary>
    internal string Label { get; } = label;

    /// <summary>The constraint's own ON CONFLICT, or null.</summary>
    internal SqlConflictResolution? OnConflict { get; } = onConflict;

    /// <summary>A row's key, or null when it has none.</summary>
    internal SqlValue[]? KeyOf(long rowId, IReadOnlyList<SqlValue> row) => keyOf(rowId, row);

    /// <summary>The rowid of another row with an equal key, or null.</summary>
    internal long? FindConflict(SqlValue[]? key, long? exceptRowId)
    {
        if (key is null || !rowIdsByHash.TryGetValue(HashOf(key), out List<long>? candidates))
        {
            return null;
        }

        foreach (long candidate in candidates)
        {
            if (candidate != exceptRowId && AreEqual(keysByRowId[candidate], key))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Keeps a row's key.</summary>
    internal void Add(long rowId, IReadOnlyList<SqlValue> row)
    {
        SqlValue[]? key = KeyOf(rowId, row);
        if (key is null)
        {
            return;
        }

        keysByRowId[rowId] = key;
        int hash = HashOf(key);
        if (!rowIdsByHash.TryGetValue(hash, out List<long>? rowIds))
        {
            rowIds = [];
            rowIdsByHash[hash] = rowIds;
        }

        rowIds.Add(rowId);
    }

    /// <summary>Forgets a row's key.</summary>
    internal void Remove(long rowId)
    {
        if (keysByRowId.Remove(rowId, out SqlValue[]? key))
        {
            rowIdsByHash[HashOf(key)].Remove(rowId);
        }
    }

    private bool AreEqual(SqlValue[] left, SqlValue[] right)
    {
        for (int index = 0; index < left.Length; index++)
        {
            if (new SqlValueComparer(collations[index]).Compare(left[index], right[index]) != 0)
            {
                return false;
            }
        }

        return true;
    }

    private int HashOf(SqlValue[] key)
    {
        HashCode hash = default;
        for (int index = 0; index < key.Length; index++)
        {
            hash.Add(HashOf(key[index], collations[index]));
        }

        return hash.ToHashCode();
    }

    // Equal values hash alike: numbers by their double (1 = 1.0), text up to any U+0000 and folded as its collation
    // folds it, so unequal values may share a hash but equal ones never differ.
    private static int HashOf(SqlValue value, SqlCollation collation) => value.StorageClass switch
    {
        SqlStorageClass.Integer => HashOfNumber(value.Integer),
        SqlStorageClass.Real => HashOfNumber(value.Real),
        SqlStorageClass.Text => StringComparer.Ordinal.GetHashCode(FoldText(value.Text, collation)),
        _ => value.Blob.Length,
    };

    private static int HashOfNumber(double number) => number == 0 ? 0 : number.GetHashCode();

    private static string FoldText(string text, SqlCollation collation)
    {
        int nul = text.IndexOf('\0', StringComparison.Ordinal);
        string prefix = nul < 0 ? text : text[..nul];
        return collation.Name switch
        {
            "NOCASE" => SqlAsciiCase.ToUpper(prefix),
            "RTRIM" => prefix.TrimEnd(' '),
            _ => prefix,
        };
    }
}
