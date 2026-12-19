using Snip.Miller.Dsl.Evaluator.Runtime;

namespace Snip.Miller.Dsl.Evaluator.Compilation;

/// <summary>The loops: <c>while</c>, <c>do</c>-<c>while</c>, the key-value <c>for</c> loops and the triple <c>for</c> (Go's <c>for.go</c> and <c>while.go</c>).</summary>
internal sealed partial class DslCompiler
{
    private const string ConditionNotBoolean = "conditional expression did not evaluate to boolean";

    private DslExecutable CompileWhileLoop(DslNode node)
    {
        DslEvaluable condition = this.CompileExpression(node.Children[0]);
        string message = ConditionNotBooleanAt(node.Children[0]);
        DslStatementBlock block = this.CompileBlock(node.Children[1]);
        return state =>
        {
            while (RequireBoolean(condition(state), message))
            {
                DslBlockExit? exit = block.Execute(state);
                if (EndsLoop(exit))
                {
                    return ExitAfterLoop(exit);
                }
            }

            return null;
        };
    }

    private DslExecutable CompileDoWhileLoop(DslNode node)
    {
        DslStatementBlock block = this.CompileBlock(node.Children[0]);
        DslEvaluable condition = this.CompileExpression(node.Children[1]);
        string message = ConditionNotBooleanAt(node.Children[1]);
        return state =>
        {
            do
            {
                DslBlockExit? exit = block.Execute(state);
                if (EndsLoop(exit))
                {
                    return ExitAfterLoop(exit);
                }
            }
            while (RequireBoolean(condition(state), message));

            return null;
        };
    }

    /// <summary>Gets whether a block's exit ends the loop it is in: <c>break</c> or <c>return</c>.</summary>
    /// <param name="exit">The block's exit.</param>
    /// <returns>Whether the loop ends.</returns>
    private static bool EndsLoop(DslBlockExit? exit) => exit is not null && exit.Kind != DslBlockExitKind.Continue;

    /// <summary>Gives what a loop ended by <paramref name="exit"/> passes on: a <c>return</c>, never a <c>break</c>.</summary>
    /// <param name="exit">The exit that ended the loop.</param>
    /// <returns>The <c>return</c>, or <see langword="null"/>.</returns>
    private static DslBlockExit? ExitAfterLoop(DslBlockExit? exit) => exit!.IsReturn ? exit : null;

    private DslExecutable CompileForLoopOneVariable(DslNode node)
    {
        string name = node.Children[0].TokenText;
        DslEvaluable collection = this.CompileExpression(node.Children[1]);
        DslStatementBlock block = this.CompileBlock(node.Children[2]);
        return state =>
        {
            MillerValue value = collection(state);
            IEnumerable<MillerValue> items = value.Kind switch
            {
                MillerValueKind.Map => [.. value.MapValue.Names.Select(MillerValue.FromString)],
                MillerValueKind.Array => value.ArrayValue,
                _ => [],
            };
            state.Locals.PushFrame();
            try
            {
                foreach (MillerValue item in items)
                {
                    state.Locals.SetAtScope(name, item);
                    DslBlockExit? exit = block.Execute(state);
                    if (EndsLoop(exit))
                    {
                        return ExitAfterLoop(exit);
                    }
                }

                return null;
            }
            finally
            {
                state.Locals.PopFrame();
            }
        };
    }

    private DslExecutable CompileForLoopTwoVariable(DslNode node) =>
        this.CompileKeyedForLoop([node.Children[0].TokenText], node.Children[1].TokenText, node.Children[2], node.Children[3]);

    private DslExecutable CompileForLoopMultivariable(DslNode node) =>
        this.CompileKeyedForLoop(
            [.. node.Children[0].Children.Select(key => key.TokenText)],
            node.Children[1].TokenText,
            node.Children[2],
            node.Children[3]);

    private DslExecutable CompileKeyedForLoop(string[] keyNames, string valueName, DslNode collectionNode, DslNode blockNode)
    {
        DslEvaluable collection = this.CompileExpression(collectionNode);
        DslKeyedLoop loop = new(keyNames, valueName, this.CompileBlock(blockNode));
        return state =>
        {
            MillerValue value = collection(state);
            state.Locals.PushFrame();
            try
            {
                DslBlockExit? exit = loop.Run(state, value.DeepCopy(), 0);
                return exit is null ? null : ExitAfterLoop(exit);
            }
            finally
            {
                state.Locals.PopFrame();
            }
        };
    }

    /// <summary>Checks a triple-for continuation as Go's <c>BuildTripleForLoopNode</c>: assignments, then one bare boolean.</summary>
    /// <param name="continuation">The continuation's statements.</param>
    private static void CheckContinuation(IReadOnlyList<DslNode> continuation)
    {
        if (continuation.SkipLast(1).Any(statement => statement.NodeType is not ("Assignment" or "CompoundAssignment")))
        {
            throw MillerDslException.ForMessage("the non-final triple-for continuation statements must be assignments");
        }

        if (continuation.Count > 0 && continuation[^1].NodeType != "BareBoolean")
        {
            string which = continuation.Count == 1 ? "the" : "the final";
            throw MillerDslException.ForMessage(which + " triple-for continuation statement must be a bare boolean");
        }
    }

    private DslExecutable CompileTripleForLoop(DslNode node)
    {
        DslStatementBlock start = this.CompileBlock(node.Children[0]);
        IReadOnlyList<DslNode> continuation = node.Children[1].Children;
        CheckContinuation(continuation);

        DslExecutable[] precontinuation = [.. continuation.SkipLast(1).Select(this.CompileStatement)];
        DslEvaluable? condition = continuation.Count > 0 ? this.CompileExpression(continuation[^1].Children[0]) : null;
        string message = continuation.Count > 0 ? "for-loop continuation did not evaluate to boolean" + LocationOf(continuation[^1].Children[0]) : string.Empty;
        DslTripleForLoop loop = new(start, precontinuation, condition, message, this.CompileBlock(node.Children[2]), this.CompileBlock(node.Children[3]));
        return loop.Execute;
    }
}
