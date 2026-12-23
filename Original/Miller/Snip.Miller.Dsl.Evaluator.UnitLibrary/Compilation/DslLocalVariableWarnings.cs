using System.Text;

namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>
/// The warnings <c>put -w</c> and <c>-W</c> print, as mlr 6.24.0's <c>pkg/dsl/cst/warn.go</c>: a walk
/// of one DSL string's tree, in order, that warns about each local variable read before any write
/// to that name earlier in the walk. Writes are the first child of an assignment, the loop
/// variables of the key-value <c>for</c> loops, parameters, and the indexed name of an indexed
/// assignment target. <c>begin</c> and <c>end</c> blocks start with no names written, functions and
/// subroutines with their parameters'; any other block shares the names written around it.
/// </summary>
internal static class DslLocalVariableWarnings
{
    /// <summary>How many leading children of each node type are written to, not read.</summary>
    private static readonly Dictionary<string, int> WrittenChildCounts = new(StringComparer.Ordinal)
    {
        ["Assignment"] = 1,
        ["CompoundAssignment"] = 1,
        ["ForLoopOneVariable"] = 1,
        ["ForLoopTwoVariable"] = 2,
        ["ForLoopMultivariable"] = 2,
        ["ParameterList"] = int.MaxValue,
    };

    /// <summary>Walks a DSL string's tree, writing a line on <paramref name="warnings"/> for each local read before it is assigned.</summary>
    /// <param name="root">The string's parsed root.</param>
    /// <param name="warnings">Where the warning lines go, each ending in a newline.</param>
    /// <returns>Whether there were no warnings.</returns>
    /// <exception cref="DslInternalCodingErrorException">A function or subroutine has a typed parameter, which mlr 6.24.0's walk does not expect.</exception>
    public static bool Check(DslNode root, StringBuilder warnings) => Walk(root, new HashSet<string>(StringComparer.Ordinal), false, warnings);

    private static bool Walk(DslNode node, HashSet<string> written, bool inAssignment, StringBuilder warnings)
    {
        bool ok = node.NodeType != "LocalVariable" || NoteLocal(node, written, inAssignment, warnings);
        HashSet<string> scope = ScopeOf(node, written);
        for (int position = 0; position < node.Children.Count; position++)
        {
            ok = DslCallStack.Run(
                (Child: node.Children[position], Scope: scope, IsWritten: IsChildWritten(node, position, inAssignment), Warnings: warnings),
                static step => Walk(step.Child, step.Scope, step.IsWritten, step.Warnings)) && ok;
        }

        return ok;
    }

    private static bool NoteLocal(DslNode node, HashSet<string> written, bool inAssignment, StringBuilder warnings)
    {
        if (inAssignment)
        {
            written.Add(node.TokenText);
            return true;
        }

        if (written.Contains(node.TokenText))
        {
            return true;
        }

        warnings.Append("Variable name ").Append(node.TokenText).Append(" might not have been assigned yet")
            .Append(DslCompiler.LocationOf(node)).Append(".\n");
        return false;
    }

    private static HashSet<string> ScopeOf(DslNode node, HashSet<string> written) => node.NodeType switch
    {
        "BeginBlock" or "EndBlock" => new HashSet<string>(StringComparer.Ordinal),
        "NamedFunctionDefinition" or "SubroutineDefinition" => ParameterNamesOf(node.Children[0]),
        _ => written,
    };

    private static bool IsChildWritten(DslNode node, int position, bool inAssignment)
    {
        if (WrittenChildCounts.TryGetValue(node.NodeType, out int writtenCount))
        {
            return position < writtenCount || inAssignment;
        }

        return node.NodeType == "ArrayOrMapIndexAccess" && inAssignment ? position == 0 : inAssignment;
    }

    /// <summary>Gives the names of a func's or subr's parameters, as Go's <c>noteParametersForWarnings</c>.</summary>
    private static HashSet<string> ParameterNamesOf(DslNode parameterList)
    {
        HashSet<string> names = new(StringComparer.Ordinal);
        foreach (DslNode parameter in ParametersIn(parameterList))
        {
            // Go's shape check: a typed parameter has two children, and mlr 6.24.0 stops here.
            if (parameter.Children.Count != 1)
            {
                throw new DslInternalCodingErrorException("warn.go", 216);
            }

            names.Add(parameter.Children[0].TokenText);
        }

        return names;
    }

    private static IEnumerable<DslNode> ParametersIn(DslNode parameterList) =>
        parameterList.Children.SelectMany(child => child.NodeType == "ParameterList" ? ParametersIn(child) : [child]);
}
