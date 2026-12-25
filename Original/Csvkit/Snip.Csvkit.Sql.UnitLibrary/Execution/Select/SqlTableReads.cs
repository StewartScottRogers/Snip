using Snip.Csvkit.Sql.Ast;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Notes which tables and views the rows of a view or a common table expression came from, so that they are kept until one of
/// those changes: a statement that writes to one table does not run a view of others again for every row.
/// </summary>
/// <param name="find">What a name stands for now: another object after every change to it, or null for nothing.</param>
/// <param name="version">Another number after each change to the database.</param>
internal sealed class SqlTableReads(Func<SqlQualifiedName, object?> find, Func<long> version)
{
    private readonly Stack<Dictionary<SqlQualifiedName, object?>> running = [];

    /// <summary>Notes that a name is read.</summary>
    internal void Note(SqlQualifiedName name)
    {
        if (running.TryPeek(out Dictionary<SqlQualifiedName, object?>? reads))
        {
            reads[name] = find(name);
        }
    }

    /// <summary>Rows as they are now: those kept, while all that they came from is as it was, or else run again.</summary>
    /// <param name="kept">What this gave before, or null.</param>
    /// <param name="run">Computes the rows.</param>
    /// <exception cref="SqlException">SQLite would report an error.</exception>
    internal SqlKeptContents Of(SqlKeptContents? kept, Func<SqlTableContents> run)
    {
        SqlKeptContents now = kept is not null && IsCurrent(kept) ? kept : Run(run);
        if (running.TryPeek(out Dictionary<SqlQualifiedName, object?>? reads))
        {
            foreach ((SqlQualifiedName name, object? was) in now.Reads)
            {
                reads[name] = was;
            }
        }

        return now;
    }

    private SqlKeptContents Run(Func<SqlTableContents> run)
    {
        Dictionary<SqlQualifiedName, object?> reads = [];
        running.Push(reads);
        try
        {
            return new SqlKeptContents(run(), reads) { Version = version() };
        }
        finally
        {
            running.Pop();
        }
    }

    private bool IsCurrent(SqlKeptContents kept)
    {
        if (kept.Version != version())
        {
            if (kept.Reads.Any(read => !ReferenceEquals(find(read.Key), read.Value)))
            {
                return false;
            }

            kept.Version = version();
        }

        return true;
    }
}
