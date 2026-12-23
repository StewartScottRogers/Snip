namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// A subroutine the program defines with <c>subr</c>, called by <c>call</c> as Go's <c>UDSCallsite</c>
/// calls it. A <c>return</c> in it also ends the block the <c>call</c> stands in, as in mlr 6.24.0.
/// </summary>
/// <param name="name">The subroutine's name.</param>
/// <param name="parameters">The parameters.</param>
internal sealed class DslUserSubroutine(string name, IReadOnlyList<DslParameter> parameters)
{
    /// <summary>Gets the subroutine's name.</summary>
    public string Name { get; } = name;

    /// <summary>Gets the parameters.</summary>
    public IReadOnlyList<DslParameter> Parameters { get; } = parameters;

    /// <summary>Gets or sets the body, set once it is compiled.</summary>
    public DslStatementBlock Body { get; set; } = new([]);

    /// <summary>Calls the subroutine.</summary>
    /// <param name="state">The program's state.</param>
    /// <param name="arguments">Give the arguments, evaluated in order.</param>
    /// <returns>The <c>return</c> that ended the body, or <see langword="null"/>.</returns>
    /// <exception cref="DslRuntimeException">An argument has the wrong type, or a statement fails.</exception>
    /// <exception cref="DslNestingTooDeepException">Subroutines call each other more deeply than snip follows.</exception>
    public DslBlockExit? Call(DslState state, IReadOnlyList<DslEvaluable> arguments)
    {
        List<MillerValue> values = [];
        for (int position = 0; position < arguments.Count; position++)
        {
            MillerValue value = arguments[position](state);
            new DslTypeGate(this.Parameters[position].Name, this.Parameters[position].TypeName).Check(value, state.Text);
            values.Add(value);
        }

        DslUserCallFrame.Enter(state, this.Parameters, values, seesCallerLocals: false);
        try
        {
            return DslCallStack.Run((this.Body, State: state), static call => call.Body.Execute(call.State));
        }
        finally
        {
            DslUserCallFrame.Leave(state, seesCallerLocals: false);
        }
    }
}
