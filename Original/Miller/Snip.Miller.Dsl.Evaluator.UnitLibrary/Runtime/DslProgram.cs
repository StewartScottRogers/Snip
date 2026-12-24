namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// A compiled Miller program (Go's CST <c>RootNode</c>): its <c>begin</c> blocks, its main statements,
/// its <c>end</c> blocks, and the functions and subroutines it defines.
/// </summary>
internal sealed class DslProgram
{
    private readonly List<DslExecutable> mainStatements = [];

    /// <summary>Gets the <c>begin</c> blocks, in program order.</summary>
    public List<DslStatementBlock> BeginBlocks { get; } = [];

    /// <summary>Gets the <c>end</c> blocks, in program order.</summary>
    public List<DslStatementBlock> EndBlocks { get; } = [];

    /// <summary>Gets the functions, by name.</summary>
    public Dictionary<string, DslUserFunction> Functions { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the subroutines, by name.</summary>
    public Dictionary<string, DslUserSubroutine> Subroutines { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the output handlers of the redirected statements, in the order they were compiled.</summary>
    public List<DslOutputHandlerManager> OutputHandlerManagers { get; } = [];

    /// <summary>
    /// Closes every redirect's handlers at end of stream, as Go's <c>ProcessEndOfStream</c> does. mlr stops at the first statement that fails
    /// and loses what the later ones still held; here their files and commands are written whole first (ADR-0359).
    /// </summary>
    /// <exception cref="DslRuntimeException">A handler did not write everything: the first failure.</exception>
    public void CloseOutputHandlers()
    {
        DslRuntimeException? first = null;
        foreach (DslOutputHandlerManager manager in this.OutputHandlerManagers)
        {
            if (first is not null && !manager.WritesOutsideTheRun)
            {
                continue;
            }

            try
            {
                manager.Close();
            }
            catch (DslRuntimeException exception)
            {
                first ??= exception;
            }
        }

        if (first is not null)
        {
            throw first;
        }
    }

    /// <summary>Adds a main statement, run for every record.</summary>
    /// <param name="statement">The statement.</param>
    public void AddMainStatement(DslExecutable statement) => this.mainStatements.Add(statement);

    /// <summary>Runs the <c>begin</c> blocks.</summary>
    /// <param name="state">The program's state.</param>
    public void ExecuteBeginBlocks(DslState state) => ExecuteAll(this.BeginBlocks, state);

    /// <summary>Runs the main statements against the current record; a <c>return</c> from a subroutine ends them early.</summary>
    /// <param name="state">The program's state.</param>
    public void ExecuteMainBlock(DslState state) => new DslStatementBlock(this.mainStatements).Execute(state);

    /// <summary>Runs the <c>end</c> blocks.</summary>
    /// <param name="state">The program's state.</param>
    public void ExecuteEndBlocks(DslState state) => ExecuteAll(this.EndBlocks, state);

    private static void ExecuteAll(List<DslStatementBlock> blocks, DslState state)
    {
        foreach (DslStatementBlock block in blocks)
        {
            block.Execute(state);
        }
    }
}
