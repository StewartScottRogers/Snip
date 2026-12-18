namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// A function the program defines with <c>func</c>, called as Go's <c>UDFCallsite</c> calls it: in a
/// frame set of its own with fresh captures, its arguments and return value held to their declared types.
/// </summary>
/// <param name="name">The function's name.</param>
/// <param name="parameters">The parameters.</param>
/// <param name="returnTypeName">The declared return type (<c>any</c> when none is declared).</param>
internal sealed class DslUserFunction(string name, IReadOnlyList<DslParameter> parameters, string returnTypeName)
{
    private readonly DslTypeGate returnGate = new("function return value", returnTypeName);

    /// <summary>Gets the function's name.</summary>
    public string Name { get; } = name;

    /// <summary>Gets the parameters.</summary>
    public IReadOnlyList<DslParameter> Parameters { get; } = parameters;

    /// <summary>Gets or sets the body, set once it is compiled (after the function is known, so it may call itself).</summary>
    public DslStatementBlock Body { get; set; } = new([]);

    /// <summary>Calls the function.</summary>
    /// <param name="state">The program's state.</param>
    /// <param name="arguments">Give the arguments, evaluated in order.</param>
    /// <returns>The returned value: absent when the body ends without <c>return</c>, error when a statement fails.</returns>
    /// <exception cref="MillerDslException">An argument or the returned value has the wrong type.</exception>
    public MillerValue Call(DslState state, IReadOnlyList<DslEvaluable> arguments)
    {
        List<MillerValue> values = [];
        for (int position = 0; position < arguments.Count; position++)
        {
            MillerValue value = arguments[position](state);
            Stop(() => new DslTypeGate(this.Parameters[position].Name, this.Parameters[position].TypeName).Check(value, state.Text));
            values.Add(value);
        }

        try
        {
            Stop(() => DslUserCallFrame.Enter(state, this.Parameters, values));
            return this.Finish(state, this.Body.Execute(state));
        }
        catch (DslRuntimeException exception)
        {
            return this.FinishWithError(state, exception);
        }
        finally
        {
            DslUserCallFrame.Leave(state);
        }
    }

    private static void Stop(Action check)
    {
        try
        {
            check();
        }
        catch (DslRuntimeException exception)
        {
            throw new MillerDslException("mlr: " + exception.Message + "\n", exception);
        }
    }

    private MillerValue Finish(DslState state, DslBlockExit? exit)
    {
        bool returnedValue = exit?.Kind == DslBlockExitKind.ReturnValue;
        MillerValue value = returnedValue ? exit!.ReturnValue! : MillerValue.Absent;
        Stop(() => this.returnGate.Check(value, state.Text));
        string description = $"function {this.Name} {(returnedValue ? "return value" : "implicit return value")}";
        return value.Kind == MillerValueKind.Absent ? state.AbsentRead(description) : value;
    }

    private MillerValue FinishWithError(DslState state, DslRuntimeException exception)
    {
        try
        {
            this.returnGate.Check(MillerValue.Error, state.Text);
        }
        catch (DslRuntimeException gateFailure)
        {
            throw new MillerDslException(gateFailure.Message, exception);
        }

        return MillerValue.Error;
    }
}
