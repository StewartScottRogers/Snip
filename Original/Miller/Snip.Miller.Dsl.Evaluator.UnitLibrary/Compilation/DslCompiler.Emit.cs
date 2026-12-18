using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>
/// The emit statements (mlr 6.24.0's <c>emit_emitp.go</c>, <c>emitf.go</c> and <c>emit1.go</c>):
/// <c>emit</c> and <c>emitp</c> plain, indexed and lashed, <c>emitf</c> and <c>emit1</c>. Redirected
/// emits are not ported yet.
/// </summary>
internal sealed partial class DslCompiler
{
    // What may be emitted by name; the name is the variable's, field's or function's.
    private static readonly HashSet<string> NamedEmittableNodeTypes = new(StringComparer.Ordinal)
    {
        "LocalVariable", "DirectOosvarValue", "IndirectOosvarValue", "BracedOosvarValue", "DirectFieldValue",
        "IndirectFieldValue", "ArrayOrMapIndexAccess", "DotOperator", "FunctionCallsite",
    };

    // What may be emitted as a map whose entries are emitted.
    private static readonly HashSet<string> NamelessEmittableNodeTypes = new(StringComparer.Ordinal) { "FullSrec", "FullOosvar", "MapLiteral" };

    // What emitf takes: a variable or field that is not indexed.
    private static readonly HashSet<string> EmitfNodeTypes = new(StringComparer.Ordinal) { "DirectOosvarValue", "LocalVariable", "DirectFieldValue" };

    private static bool IsNamedEmittable(DslNode node) => NamedEmittableNodeTypes.Contains(node.NodeType);

    private static bool IsEmittable(DslNode node) => IsNamedEmittable(node) || NamelessEmittableNodeTypes.Contains(node.NodeType);

    private static void RefuseRedirect(DslNode node)
    {
        if (node.Children[0].NodeType.StartsWith("Redirect", StringComparison.Ordinal))
        {
            throw NotYetPorted(node.NodeType + " with a redirect");
        }
    }

    private DslExecutable CompileEmit1(DslNode node)
    {
        DslEvaluable emittable = this.CompileExpression(node.Children[0]);
        return state =>
        {
            MillerValue value = emittable(state);
            if (value.Kind == MillerValueKind.Map)
            {
                state.EmitRecord(value.MapValue.Copy());
            }

            return null;
        };
    }

    private DslExecutable CompileEmitf(DslNode node)
    {
        RefuseRedirect(node);
        DslNode? unnamed = node.Children.FirstOrDefault(child => !EmitfNodeTypes.Contains(child.NodeType));
        if (unnamed is not null)
        {
            throw MillerDslException.ForMessage($"can't get name of node type \"{unnamed.NodeType}\" for emitf");
        }

        (string Name, DslEvaluable Value)[] emittables = [.. node.Children.Select(child => (StripLeadingSigil(child.TokenText), this.CompileExpression(child)))];
        return state =>
        {
            MillerMap record = new();
            foreach ((string name, DslEvaluable value) in emittables)
            {
                MillerValue emitted = value(state);
                if (emitted.Kind != MillerValueKind.Absent)
                {
                    record.Put(name, emitted.DeepCopy());
                }
            }

            state.EmitRecord(record);
            return null;
        };
    }

    private DslExecutable CompileEmitX(DslNode node, bool isEmitP)
    {
        RefuseRedirect(node);
        (IReadOnlyList<DslNode> emittables, IReadOnlyList<DslNode> keys) = SplitEmittablesFromKeys(node.Children);
        DslEvaluable[] indexEvaluables = [.. keys.Select(this.CompileExpression)];
        DslEmitStatement statement = emittables.Count == 1
            ? this.CompileUnlashedEmit(emittables[0], indexEvaluables, isEmitP)
            : this.CompileLashedEmit(emittables, indexEvaluables, isEmitP);
        return statement.Execute;
    }

    // Go's normalization of the parser's emit node into the emittables and the names after them.
    private static (IReadOnlyList<DslNode> Emittables, IReadOnlyList<DslNode> Keys) SplitEmittablesFromKeys(IReadOnlyList<DslNode> children)
    {
        if (children.Count == 1)
        {
            return (children, []);
        }

        if (children.Count == 2 && children[0].NodeType == "FcnArgs")
        {
            // emit (@a, @b), "x": the lashed list, then the names.
            return (children[0].Children, children[1].Children);
        }

        return IsLashedList(children) ? (children, []) : ([children[0]], [.. children.Skip(1)]);
    }

    // Two named emittables are lashed (so emit @a, $b is lashed); three or more when every one may be emitted.
    private static bool IsLashedList(IReadOnlyList<DslNode> children) =>
        children.Count == 2 ? children.All(IsNamedEmittable) : children.All(IsEmittable);

    private static bool IsAllOosvarsKeyword(DslNode node) => node.NodeType == "LocalVariable" && node.TokenText == "all";

    private static MillerValue AllOosvars(DslState state) => MillerValue.FromMap(state.Oosvars);

    private static DslNode Unparenthesized(DslNode node) => node.NodeType == "Parenthesized" ? node.Children[0] : node;

    private DslEmitStatement CompileUnlashedEmit(DslNode emittable, DslEvaluable[] indexEvaluables, bool isEmitP)
    {
        DslNode child = Unparenthesized(emittable);
        if (IsAllOosvarsKeyword(child))
        {
            return new DslEmitStatement(AllOosvars, indexEvaluables, isEmitP);
        }

        if (IsNamedEmittable(child))
        {
            return new DslEmitStatement([EmitKeyName(child)], [this.CompileExpression(child)], indexEvaluables, isEmitP);
        }

        if (NamelessEmittableNodeTypes.Contains(child.NodeType))
        {
            return new DslEmitStatement(this.CompileExpression(child), indexEvaluables, isEmitP);
        }

        throw MillerDslException.ForMessage("unlashed-emit node types must be local variables, field names, oosvars, or maps; got " + child.NodeType);
    }

    private DslEmitStatement CompileLashedEmit(IReadOnlyList<DslNode> emittables, DslEvaluable[] indexEvaluables, bool isEmitP)
    {
        DslNode? refused = emittables.FirstOrDefault(child => !IsEmittable(child));
        if (refused is not null)
        {
            throw MillerDslException.ForMessage("lashed-emit node types must be local variables, field names, oosvars, or maps; got " + refused.NodeType);
        }

        return new DslEmitStatement([.. emittables.Select(EmitKeyName)], [.. emittables.Select(this.CompileExpression)], indexEvaluables, isEmitP);
    }

    // Go's emitKeyName: @v[1] and $a . $b are named for their base; @{v} for what is inside the braces.
    private static string EmitKeyName(DslNode node)
    {
        DslNode named = node;
        while (named.NodeType is "ArrayOrMapIndexAccess" or "DotOperator")
        {
            named = named.Children[0];
        }

        return named.NodeType == "BracedOosvarValue" ? named.TokenText[2..^1] : StripLeadingSigil(named.TokenText);
    }

    private static string StripLeadingSigil(string tokenText) =>
        tokenText.StartsWith('$') || tokenText.StartsWith('@') ? tokenText[1..] : tokenText;
}
