using System.Numerics;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Parsing.Expressions;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Checks, before a view runs, that putting each view's SELECT in place of its name comes to an end SQLite allows. The
/// views may come from an untrusted file. Each error is observed from the sqlite3 3.50.4 shell: a view that reads itself,
/// however indirectly; expressions around and in the views deeper than SQLite's limit; and a table or view read more than
/// 65535 times, as views that each read the last twice soon do. Past this library's own limit on levels (ADR-0178) the
/// views are <c>parser stack overflow</c>. The time taken grows with the number of places that read, not with the expansion.
/// </summary>
internal sealed class SqlViewExpansion
{
    /// <summary>The most times SQLite lets one statement read a table or view.</summary>
    internal const int MostReferences = 65535;

    private readonly SqlCatalogue catalogue;
    private readonly HashSet<SqlView> open = [];
    private readonly Dictionary<SqlView, Depth> depths = [];

    // Each view after every view it reads.
    private readonly List<SqlView> finished = [];

    private SqlViewExpansion(SqlCatalogue catalogue)
    {
        this.catalogue = catalogue;
    }

    /// <summary>Checks a view and every view it reads.</summary>
    /// <exception cref="SqlException">The views cannot be expanded.</exception>
    internal static void RequireAllowed(SqlCatalogue catalogue, SqlView view)
    {
        SqlViewExpansion expansion = new(catalogue);
        expansion.Measure(view, default);
        expansion.RequireFewReferences(view);
    }

    // Recurses at most once a level, as a view has at least one and the levels above are checked first.
    private Depth Measure(SqlView view, Depth above)
    {
        if (open.Contains(view))
        {
            throw new SqlException($"view {view.Name} is circularly defined");
        }

        if (!depths.TryGetValue(view, out Depth depth))
        {
            depth = new Depth(view.References.TreeDepth, view.References.Levels);
            RequireWithinLimits(above, depth);
            depth = MeasureViewsReadBy(view, above, depth);
            depths.Add(view, depth);
            finished.Add(view);
        }

        RequireWithinLimits(above, depth);
        return depth;
    }

    private Depth MeasureViewsReadBy(SqlView view, Depth above, Depth own)
    {
        open.Add(view);
        Depth deepest = own;
        foreach (SqlTableUse use in view.References.Read)
        {
            if (Find(view, use) is SqlView read)
            {
                Depth inside = Measure(read, new Depth(above.Tree + use.EnclosingHeight, above.Levels + own.Levels));
                deepest = new Depth(Math.Max(deepest.Tree, use.EnclosingHeight + inside.Tree), Math.Max(deepest.Levels, own.Levels + inside.Levels));
            }
        }

        open.Remove(view);
        return deepest;
    }

    private static void RequireWithinLimits(Depth above, Depth depth)
    {
        SqlNestingLimits.RequireTreeDepth(above.Tree + depth.Tree);
        SqlNestingLimits.RequireLevels(above.Levels + depth.Levels);
    }

    private void RequireFewReferences(SqlView root)
    {
        Dictionary<SqlTableOrView, BigInteger> references = new() { [root] = BigInteger.One };
        foreach (SqlView view in Enumerable.Reverse(finished))
        {
            foreach (SqlTableOrView read in view.References.Read.Select(use => Find(view, use)).OfType<SqlTableOrView>())
            {
                references[read] = references.GetValueOrDefault(read) + references[view];
            }
        }

        // SQLite names the first to pass the limit as it expands; that is the one read most often.
        (SqlTableOrView most, BigInteger count) = references.MaxBy(entry => entry.Value);
        if (count > MostReferences)
        {
            throw new SqlException($"too many references to \"{most.Name}\": max {MostReferences}");
        }
    }

    private SqlTableOrView? Find(SqlView reader, SqlTableUse use)
    {
        SqlQualifiedName name = use.Name;
        return catalogue.FindTableOrView(name.Schema is null && reader.Schema != SqlCatalogue.TempSchema ? name with { Schema = reader.Schema } : name);
    }

    /// <summary>How deep a view nests once the views it reads are in place.</summary>
    /// <param name="Tree">In SQLite's count of expressions.</param>
    /// <param name="Levels">In this library's count of everything.</param>
    private readonly record struct Depth(int Tree, int Levels);
}
