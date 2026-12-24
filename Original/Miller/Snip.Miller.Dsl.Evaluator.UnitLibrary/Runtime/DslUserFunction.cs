namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// A function the program defines, named with <c>func f(...)</c> or as a function literal
/// <c>func(...) {...}</c>, called as Go's <c>UDFCallsite</c> calls it: with fresh captures, its
/// arguments and return value held to their declared types. A named function runs in a frame set of
/// its own; a literal runs in one more frame, so it sees the locals where it is called.
/// </summary>
/// <param name="name">The function's name: its own, or <c>function-literal-000001</c> and so on for a literal.</param>
/// <param name="parameters">The parameters.</param>
/// <param name="returnTypeName">The declared return type (<c>any</c> when none is declared).</param>
/// <param name="isFunctionLiteral">Whether the function is a literal.</param>
internal sealed class DslUserFunction(string name, IReadOnlyList<DslParameter> parameters, string returnTypeName, bool isFunctionLiteral)
{
    private readonly DslTypeGate returnGate = new("function return value", returnTypeName);

    /// <summary>Gets the function's name.</summary>
    public string Name { get; } = name;

    /// <summary>Gets the parameters.</summary>
    public IReadOnlyList<DslParameter> Parameters { get; } = parameters;

    /// <summary>Gets or sets the body, set once it is compiled (after the function is known, so it may call itself).</summary>
    public DslStatementBlock Body { get; set; } = new([]);

    /// <summary>Gives the funct value that holds this function and prints as its name.</summary>
    /// <returns>The funct value.</returns>
    public MillerValue ToValue() => MillerValue.FromFunction(this, this.Name);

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

        return this.CallWithValues(state, values);
    }

    /// <summary>Calls the function as a local holding it is called (<c>f(1)</c> after <c>f = func(a) {...}</c>), checking the argument count first.</summary>
    /// <param name="state">The program's state.</param>
    /// <param name="arguments">Give the arguments, evaluated in order.</param>
    /// <returns>The returned value.</returns>
    /// <exception cref="MillerDslException">The argument count is not the function's, or a value has the wrong type.</exception>
    public MillerValue CallThroughValue(DslState state, IReadOnlyList<DslEvaluable> arguments) =>
        arguments.Count == this.Parameters.Count
            ? this.Call(state, arguments)
            : throw new MillerDslException($"mlr: function \"{this.Name}\" invoked with argument count {arguments.Count}; expected {this.Parameters.Count}.\n");

    /// <summary>Calls the function on values already evaluated, as a higher-order function such as <c>apply</c> does.</summary>
    /// <param name="state">The program's state.</param>
    /// <param name="values">The arguments' values, one per parameter.</param>
    /// <returns>The returned value.</returns>
    /// <exception cref="MillerDslException">A value or the returned value has the wrong type.</exception>
    /// <exception cref="DslNestingTooDeepException">Functions call each other more deeply than snip follows.</exception>
    public MillerValue CallWithValues(DslState state, IReadOnlyList<MillerValue> values) =>
        DslCallStack.Run((Function: this, State: state, Values: values), static call => call.Function.CallOnThisStack(call.State, call.Values));

    private MillerValue CallOnThisStack(DslState state, IReadOnlyList<MillerValue> values)
    {
        try
        {
            Stop(() => DslUserCallFrame.Enter(state, this.Parameters, values, isFunctionLiteral));
            return this.Finish(state, this.Body.Execute(state));
        }
        catch (DslRuntimeException exception)
        {
            return this.FinishWithError(state, exception);
        }
        finally
        {
            DslUserCallFrame.Leave(state, isFunctionLiteral);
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

        return MillerError.Because(exception.Message);
    }
}
