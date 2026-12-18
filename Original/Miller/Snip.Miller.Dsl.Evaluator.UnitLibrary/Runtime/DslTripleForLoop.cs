namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// <c>for (start; continuation; update) { body }</c>, as Go's <c>TripleForLoopNode</c>: the start
/// statements run once in the loop's own frame, the continuation's assignments and boolean before
/// each pass (an empty continuation is true), the update after each pass in a frame of its own.
/// </summary>
/// <param name="start">The start statements.</param>
/// <param name="precontinuation">The continuation's assignments before its boolean.</param>
/// <param name="condition">The continuation's boolean, or <see langword="null"/> when it is empty.</param>
/// <param name="conditionMessage">The error when the continuation's boolean is not boolean, ending with where it starts.</param>
/// <param name="update">The update statements.</param>
/// <param name="body">The loop's body.</param>
internal sealed class DslTripleForLoop(
    DslStatementBlock start,
    IReadOnlyList<DslExecutable> precontinuation,
    DslEvaluable? condition,
    string conditionMessage,
    DslStatementBlock update,
    DslStatementBlock body)
{
    /// <summary>Runs the loop.</summary>
    /// <param name="state">The program's state.</param>
    /// <returns>The <c>return</c> that ended the loop, or <see langword="null"/>.</returns>
    public DslBlockExit? Execute(DslState state)
    {
        state.Locals.PushFrame();
        try
        {
            start.ExecuteFrameless(state);
            while (this.Continues(state))
            {
                DslBlockExit? exit = body.Execute(state);
                if (exit is not null && exit.Kind != DslBlockExitKind.Continue)
                {
                    return exit.IsReturn ? exit : null;
                }

                update.Execute(state);
            }

            return null;
        }
        finally
        {
            state.Locals.PopFrame();
        }
    }

    private bool Continues(DslState state)
    {
        foreach (DslExecutable assignment in precontinuation)
        {
            assignment(state);
        }

        if (condition is null)
        {
            return true;
        }

        MillerValue value = condition(state);
        return value.Kind == MillerValueKind.Boolean
            ? value.BooleanValue
            : throw new DslRuntimeException(conditionMessage);
    }
}
