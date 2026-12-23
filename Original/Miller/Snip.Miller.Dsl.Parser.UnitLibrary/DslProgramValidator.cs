namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// The checks mlr 6.24.0 makes on a parsed program before building it (<c>pkg/dsl/cst/validate.go</c>):
/// where <c>begin</c>, <c>end</c>, <c>func</c>, <c>subr</c>, <c>break</c>, <c>continue</c> and
/// <c>return</c> may stand, what may be assigned to or unset, loop variables named twice, fields inside
/// <c>begin</c> and <c>end</c>, and <c>filter</c>'s empty program and <c>filter</c> keyword. The first
/// broken rule in a depth-first walk is the one reported, and a node is checked before its children.
/// </summary>
public static class DslProgramValidator
{
    private static readonly HashSet<string> LoopNodeTypes = new(StringComparer.Ordinal)
    {
        "WhileLoop", "DoWhileLoop", "ForLoopOneVariable", "ForLoopTwoVariable", "ForLoopMultivariable", "TripleForLoop",
    };

    private static readonly HashSet<string> AssignableNodeTypes = new(StringComparer.Ordinal)
    {
        "ArrayOrMapIndexAccess", "DotOperator", "ArraySliceLoHi", "ArraySliceHiOnly", "ArraySliceLoOnly", "ArraySliceFull",
        "DirectFieldValue", "BracedFieldValue", "EnvironmentVariable", "DirectOosvarValue", "BracedOosvarValue", "FullOosvar",
        "FullSrec", "IndirectFieldValue", "IndirectOosvarValue", "LocalVariable", "TypedeclLocalVariable",
    };

    private static readonly HashSet<string> RecordNodeTypes = new(StringComparer.Ordinal) { "DirectFieldValue", "IndirectFieldValue", "FullSrec" };

    private static readonly Dictionary<string, string> TopLevelOnly = new(StringComparer.Ordinal)
    {
        ["BeginBlock"] = "begin blocks can only be at top level",
        ["EndBlock"] = "end blocks can only be at top level",
        ["NamedFunctionDefinition"] = "func blocks can only be at top level",
        ["SubroutineDefinition"] = "subr blocks can only be at top level",
    };

    private static readonly Dictionary<string, Func<DslNode, DslValidationScope, string?>> PlacementChecks = new(StringComparer.Ordinal)
    {
        ["FilterStatement"] = new(CheckFilterKeyword),
        ["ForLoopTwoVariable"] = new(CheckLoopVariables),
        ["ForLoopMultivariable"] = new(CheckLoopVariables),
        ["BreakStatement"] = new(CheckLoopControl),
        ["ContinueStatement"] = new(CheckLoopControl),
        ["ReturnStatement"] = new(CheckReturn),
    };

    /// <summary>Checks a parsed program.</summary>
    /// <param name="root">The program's root, a <c>StatementBlock</c>.</param>
    /// <param name="kind">The verb the program belongs to.</param>
    /// <exception cref="DslValidationException">The program breaks a rule; the message is Miller's.</exception>
    public static void Validate(DslNode root, DslProgramKind kind)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (root.Children.Count == 0 && kind == DslProgramKind.Filter)
        {
            throw new DslValidationException("filter statement must not be empty");
        }

        DslValidationScope topLevel = new(kind, AtTopLevel: true, InLoop: false, InBeginOrEnd: false, InFunction: false, InSubroutine: false);
        foreach (DslNode statement in root.Children)
        {
            Visit(statement, topLevel, DslValidationRole.Statement);
        }
    }

    private static void Visit(DslNode node, DslValidationScope scope, DslValidationRole role)
    {
        Throw(PlacementError(node, scope) ?? RecordError(node, scope) ?? RoleError(node, role));
        DslValidationScope inner = Enter(node, scope);
        for (int position = 0; position < node.Children.Count; position++)
        {
            DslCallStack.Run(
                (Child: node.Children[position], Scope: inner, Role: RoleOfChild(node, position)),
                static step => Visit(step.Child, step.Scope, step.Role));
        }
    }

    private static void Throw(string? error)
    {
        if (error is not null)
        {
            throw new DslValidationException(error);
        }
    }

    private static string? PlacementError(DslNode node, DslValidationScope scope)
    {
        if (TopLevelOnly.TryGetValue(node.NodeType, out string? message))
        {
            return scope.AtTopLevel ? null : message;
        }

        return PlacementChecks.TryGetValue(node.NodeType, out Func<DslNode, DslValidationScope, string?>? check) ? check(node, scope) : null;
    }

    private static string? RecordError(DslNode node, DslValidationScope scope) =>
        scope.InBeginOrEnd && RecordNodeTypes.Contains(node.NodeType) ? "begin/end blocks cannot refer to records via $x, $*, etc" : null;

    private static string? CheckFilterKeyword(DslNode node, DslValidationScope scope) =>
        scope.Kind == DslProgramKind.Filter ? "filter expressions must not also contain the \"filter\" keyword" : null;

    // mlr 6.24.0 names break for continue too.
    private static string? CheckLoopControl(DslNode node, DslValidationScope scope) =>
        scope.InLoop ? null : "break statements are only valid within for/do/while loops";

    // As in Go, a function literal inside a subr is in both: its return must and must not give a value.
    private static string? CheckReturn(DslNode node, DslValidationScope scope)
    {
        bool returnsValue = node.Children.Count > 0;
        if (scope.InFunction && !returnsValue)
        {
            return "return statements in func blocks must return a value";
        }

        if (scope.InSubroutine && returnsValue)
        {
            return "return statements in subr blocks must not return a value";
        }

        return scope.InFunction || scope.InSubroutine ? null : "return statements are only valid within func/subr blocks";
    }

    private static string? CheckLoopVariables(DslNode node, DslValidationScope scope)
    {
        List<string> names = node.NodeType == "ForLoopTwoVariable"
            ? [node.Children[0].TokenText]
            : [.. node.Children[0].Children.Select(child => child.TokenText)];
        names.Add(node.Children[1].TokenText);
        HashSet<string> seen = new(StringComparer.Ordinal);
        string? repeated = names.FirstOrDefault(name => !seen.Add(name));
        return repeated is null ? null : $"redefinition of variable {repeated} in the same scope";
    }

    private static string? RoleError(DslNode node, DslValidationRole role)
    {
        if (role == DslValidationRole.Statement || AssignableNodeTypes.Contains(node.NodeType))
        {
            return null;
        }

        return node.NodeType + " is not valid " + (role == DslValidationRole.AssignmentTarget ? "on the left-hand side of an assignment" : "for unset statement");
    }

    private static DslValidationRole RoleOfChild(DslNode parent, int position) => parent.NodeType switch
    {
        "Assignment" or "CompoundAssignment" when position == 0 => DslValidationRole.AssignmentTarget,
        "Unset" => DslValidationRole.UnsetTarget,
        _ => DslValidationRole.Statement,
    };

    private static readonly Dictionary<string, Func<DslValidationScope, DslValidationScope>> ScopeChanges = new(StringComparer.Ordinal)
    {
        ["BeginBlock"] = scope => scope with { InBeginOrEnd = true },
        ["EndBlock"] = scope => scope with { InBeginOrEnd = true },
        ["NamedFunctionDefinition"] = scope => scope with { InFunction = true },
        ["UnnamedFunctionDefinition"] = scope => scope with { InFunction = true },
        ["SubroutineDefinition"] = scope => scope with { InSubroutine = true },
    };

    private static DslValidationScope Enter(DslNode node, DslValidationScope scope)
    {
        DslValidationScope inner = scope with { AtTopLevel = false, InLoop = scope.InLoop || LoopNodeTypes.Contains(node.NodeType) };
        return ScopeChanges.TryGetValue(node.NodeType, out Func<DslValidationScope, DslValidationScope>? change) ? change(inner) : inner;
    }
}
