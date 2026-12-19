using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>Assignment targets and <c>unset</c> operands (Go's <c>BuildAssignableNode</c>).</summary>
internal sealed partial class DslCompiler
{
    private static readonly Func<DslState, MillerMap?> RecordOf = state => state.Record;

    private static readonly Func<DslState, MillerMap?> OosvarsOf = state => state.Oosvars;

    // The targets that need no compiler instance; kept apart so that the building method stays simple.
    private static readonly Dictionary<string, Func<DslNode, IDslAssignable>> NamedTargetCompilers = new(StringComparer.Ordinal)
    {
        ["DirectFieldValue"] = node => NamedEntry(RecordOf, node),
        ["BracedFieldValue"] = node => NamedEntry(RecordOf, node),
        ["FullSrec"] = _ => new DslWholeMapAssignable(RecordOf),
        ["DirectOosvarValue"] = node => NamedEntry(OosvarsOf, node),
        ["BracedOosvarValue"] = node => NamedEntry(OosvarsOf, node),
        ["FullOosvar"] = _ => new DslWholeMapAssignable(OosvarsOf),
        ["LocalVariable"] = node => new DslLocalAssignable(node.TokenText, null),
        ["TypedeclLocalVariable"] = node => new DslLocalAssignable(node.Children[1].TokenText, node.Children[0].TokenText),
    };

    private Dictionary<string, Func<DslNode, IDslAssignable>> BuildAssignableCompilers() => new(NamedTargetCompilers, StringComparer.Ordinal)
    {
        ["IndirectFieldValue"] = this.CompileIndirectFieldTarget,
        ["IndirectOosvarValue"] = node => new DslMapEntryAssignable(OosvarsOf, this.CompileExpression(node.Children[0])),
        ["ArrayOrMapIndexAccess"] = this.CompileIndexedTarget,
        ["DotOperator"] = this.CompileIndexedTarget,
        ["EnvironmentVariable"] = node => new DslEnvironmentAssignable(this.CompileEnvironmentName(node.Children[0])),
    };

    private static DslMapEntryAssignable NamedEntry(Func<DslState, MillerMap?> mapOf, DslNode node) =>
        new(mapOf, DslLiterals.Constant(MillerValue.FromString(StripSigil(node.TokenText))));

    private IDslAssignable CompileIndirectFieldTarget(DslNode node)
    {
        DslNode child = node.Children[0];
        if (!IsSingletonArrayLiteral(child))
        {
            return new DslMapEntryAssignable(RecordOf, this.CompileExpression(child));
        }

        DslNode inner = child.Children[0];
        bool byValue = IsSingletonArrayLiteral(inner);
        return new DslPositionalFieldAssignable(this.CompileExpression(byValue ? inner.Children[0] : inner), byValue);
    }

    private IDslAssignable CompileIndexedTarget(DslNode node)
    {
        List<DslEvaluable> indices = [];
        DslNode walker = node;
        while (walker.NodeType is "ArrayOrMapIndexAccess" or "DotOperator")
        {
            indices.Insert(0, walker.NodeType == "DotOperator"
                ? DslLiterals.Constant(MillerValue.FromString(walker.Children[1].TokenText))
                : this.CompileExpression(walker.Children[1]));
            walker = walker.Children[0];
        }

        return new DslIndexedAssignable(this.CompileAssignable(walker), indices);
    }
}
