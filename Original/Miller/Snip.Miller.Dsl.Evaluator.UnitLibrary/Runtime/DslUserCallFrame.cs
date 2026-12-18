namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// Enters and leaves a function's or subroutine's frame, with fresh captures and the parameters bound:
/// a frame set of its own for a named function or subroutine, which never sees its caller's locals, or
/// one more frame for a function literal, which sees the locals of where it is called (Go's
/// <c>EvaluateWithArguments</c>).
/// </summary>
internal static class DslUserCallFrame
{
    /// <summary>Enters the frame and binds the parameters.</summary>
    /// <param name="state">The program's state.</param>
    /// <param name="parameters">The parameters.</param>
    /// <param name="values">The arguments' values.</param>
    /// <param name="seesCallerLocals">Whether the frame is a function literal's, which walks out to its caller's locals.</param>
    /// <exception cref="DslRuntimeException">Two parameters have the same name, or a value has the wrong type.</exception>
    public static void Enter(DslState state, IReadOnlyList<DslParameter> parameters, IReadOnlyList<MillerValue> values, bool seesCallerLocals)
    {
        if (seesCallerLocals)
        {
            state.Locals.PushFrame();
        }
        else
        {
            state.Locals.PushFrameSet();
        }

        state.PushCapturesFrame();
        for (int position = 0; position < values.Count; position++)
        {
            state.Locals.DefineTyped(parameters[position].Name, parameters[position].TypeName, values[position]);
        }
    }

    /// <summary>Leaves the frame.</summary>
    /// <param name="state">The program's state.</param>
    /// <param name="seesCallerLocals">What <see cref="Enter"/> was given.</param>
    public static void Leave(DslState state, bool seesCallerLocals)
    {
        state.PopCapturesFrame();
        if (seesCallerLocals)
        {
            state.Locals.PopFrame();
        }
        else
        {
            state.Locals.PopFrameSet();
        }
    }
}
