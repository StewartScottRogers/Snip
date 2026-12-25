namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>A compiled curly-braced block: its statements, run in order until one leaves the block early.</summary>
/// <param name="statements">The statements.</param>
internal sealed class DslStatementBlock(IReadOnlyList<DslExecutable> statements)
{
    /// <summary>
    /// Runs the block in a new frame for its locals. Every pass of a loop and every function call comes here, so here a cancelled run stops,
    /// also in a loop or a recursion without end (ADR-0381).
    /// </summary>
    /// <param name="state">The program's state.</param>
    /// <returns>How a statement left the block early, or <see langword="null"/>.</returns>
    /// <exception cref="OperationCanceledException">The run is cancelled.</exception>
    public DslBlockExit? Execute(DslState state)
    {
        state.ThrowIfCancelled();
        state.Locals.PushFrame();
        try
        {
            return this.ExecuteFrameless(state);
        }
        finally
        {
            state.Locals.PopFrame();
        }
    }

    /// <summary>Runs the block in the current frame (a triple-for's start and update statements).</summary>
    /// <param name="state">The program's state.</param>
    /// <returns>How a statement left the block early, or <see langword="null"/>.</returns>
    public DslBlockExit? ExecuteFrameless(DslState state)
    {
        foreach (DslExecutable statement in statements)
        {
            DslBlockExit? exit = statement(state);
            if (exit is not null)
            {
                return exit;
            }
        }

        return null;
    }
}
