using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>The statements other than loops: assignments, unset, filters, conditionals, calls, returns and printing.</summary>
internal sealed partial class DslCompiler
{
    private Dictionary<string, Func<DslNode, DslExecutable>> BuildStatementCompilers() => new(StringComparer.Ordinal)
    {
        ["Assignment"] = this.CompileAssignment,
        ["CompoundAssignment"] = this.CompileCompoundAssignment,
        ["Unset"] = this.CompileUnset,
        ["BareBoolean"] = this.CompileBareBoolean,
        ["FilterStatement"] = this.CompileFilterStatement,
        ["IfChain"] = this.CompileIfChain,
        ["CondBlock"] = this.CompileCondBlock,
        ["WhileLoop"] = this.CompileWhileLoop,
        ["DoWhileLoop"] = this.CompileDoWhileLoop,
        ["ForLoopOneVariable"] = this.CompileForLoopOneVariable,
        ["ForLoopTwoVariable"] = this.CompileForLoopTwoVariable,
        ["ForLoopMultivariable"] = this.CompileForLoopMultivariable,
        ["TripleForLoop"] = this.CompileTripleForLoop,
        ["BreakStatement"] = _ => _ => DslBlockExit.Break,
        ["ContinueStatement"] = _ => _ => DslBlockExit.Continue,
        ["ReturnStatement"] = this.CompileReturn,
        ["SubroutineCallsite"] = this.CompileSubroutineCall,
        ["PrintStatement"] = node => this.CompilePrint(node, "\n", toStandardError: false),
        ["PrintnStatement"] = node => this.CompilePrint(node, string.Empty, toStandardError: false),
        ["EprintStatement"] = node => this.CompilePrint(node, "\n", toStandardError: true),
        ["EprintnStatement"] = node => this.CompilePrint(node, string.Empty, toStandardError: true),
        ["EmitStatement"] = node => this.CompileEmitX(node, isEmitP: false),
        ["EmitPStatement"] = node => this.CompileEmitX(node, isEmitP: true),
        ["EmitFStatement"] = this.CompileEmitf,
        ["Emit1Statement"] = this.CompileEmit1,
    };

    private DslExecutable CompileAssignment(DslNode node) =>
        Assign(this.CompileAssignable(node.Children[0]), this.CompileExpression(node.Children[1]));

    private DslExecutable CompileCompoundAssignment(DslNode node)
    {
        string operatorText = node.Children[1].TokenText;
        DslEvaluable current = this.CompileExpression(node.Children[0]);
        DslEvaluable operand = this.CompileExpression(node.Children[2]);
        DslEvaluable combined = this.CompileCallOf(operatorText[..^1], [current, operand]);
        return Assign(this.CompileAssignable(node.Children[0]), combined);
    }

    private static DslExecutable Assign(IDslAssignable target, DslEvaluable value) =>
        state =>
        {
            MillerValue rvalue = value(state);
            if (rvalue.Kind != MillerValueKind.Absent)
            {
                target.Assign(state, rvalue);
            }

            return null;
        };

    private DslExecutable CompileUnset(DslNode node)
    {
        IDslAssignable[] targets = [.. node.Children.Select(child => child.NodeType == "LocalVariable" && child.TokenText == "all"
            ? new DslWholeMapAssignable(state => state.Oosvars)
            : this.CompileAssignable(child))];
        return state =>
        {
            foreach (IDslAssignable target in targets)
            {
                target.Unassign(state);
            }

            return null;
        };
    }

    private DslExecutable CompileBareBoolean(DslNode node)
    {
        DslEvaluable condition = this.CompileExpression(node.Children[0]);
        bool decides = this.kind == DslProgramKind.Filter;
        return state =>
        {
            MillerValue value = condition(state);
            state.FilterCondition = decides ? value : state.FilterCondition;
            return null;
        };
    }

    private DslExecutable CompileFilterStatement(DslNode node)
    {
        DslEvaluable condition = this.CompileExpression(node.Children[0]);
        return state =>
        {
            state.FilterCondition = condition(state).DeepCopy();
            return null;
        };
    }

    private DslExecutable CompileIfChain(DslNode node)
    {
        (DslEvaluable? Condition, DslStatementBlock Block)[] items = [.. node.Children.Select(item => item.Children.Count == 2
            ? (this.CompileExpression(item.Children[0]), this.CompileBlock(item.Children[1]))
            : ((DslEvaluable?)null, this.CompileBlock(item.Children[0])))];
        return state =>
        {
            foreach ((DslEvaluable? condition, DslStatementBlock block) in items)
            {
                if (condition is null || RequireBoolean(condition(state), ConditionNotBoolean))
                {
                    return block.Execute(state);
                }
            }

            return null;
        };
    }

    private DslExecutable CompileCondBlock(DslNode node)
    {
        DslEvaluable condition = this.CompileExpression(node.Children[0]);
        DslStatementBlock block = this.CompileBlock(node.Children[1]);
        return state => IsTrueOrAbsentFalse(condition(state)) ? block.Execute(state) : null;
    }

    /// <summary>Reads an <c>if</c> or pattern-action condition: absent counts as false, anything but a boolean stops.</summary>
    /// <param name="condition">The condition's value.</param>
    /// <returns>Whether the block runs.</returns>
    private static bool IsTrueOrAbsentFalse(MillerValue condition) =>
        condition.Kind != MillerValueKind.Absent && RequireBoolean(condition, "conditional expression did not evaluate to boolean");

    private static bool RequireBoolean(MillerValue condition, string message) =>
        condition.Kind == MillerValueKind.Boolean ? condition.BooleanValue : throw new DslRuntimeException(message);

    private DslExecutable CompileReturn(DslNode node)
    {
        if (node.Children.Count == 0)
        {
            return _ => DslBlockExit.ReturnVoid;
        }

        DslEvaluable value = this.CompileExpression(node.Children[0]);
        return state => DslBlockExit.Return(value(state).DeepCopy());
    }

    private DslExecutable CompileSubroutineCall(DslNode node)
    {
        string name = node.TokenText;
        DslEvaluable[] arguments = [.. node.Children.Select(this.CompileExpression)];
        this.subroutineCallsites.Add((name, arguments.Length));
        return state => this.Program.Subroutines[name].Call(state, arguments);
    }

    private DslExecutable CompilePrint(DslNode node, string terminator, bool toStandardError)
    {
        if (node.Children.Count > 0 && node.Children[0].NodeType.StartsWith("Redirect", StringComparison.Ordinal))
        {
            throw NotYetPorted(node.NodeType + " with a redirect");
        }

        DslEvaluable[] arguments = [.. node.Children.Select(this.CompileExpression)];
        return state =>
        {
            string text = string.Join(' ', arguments.Select(argument => state.Text.ForPrint(argument(state)))) + terminator;
            IDslTextOutput output = state.Environment.TextOutput;
            if (toStandardError)
            {
                output.WriteStandardError(text);
            }
            else
            {
                output.WriteStandardOutput(text);
            }

            return null;
        };
    }
}
