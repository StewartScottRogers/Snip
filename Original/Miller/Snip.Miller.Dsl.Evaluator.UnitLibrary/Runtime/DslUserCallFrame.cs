namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>Enters and leaves a function's or subroutine's frame: a frame set of its own, fresh captures, the parameters bound.</summary>
internal static class DslUserCallFrame
{
    /// <summary>Enters the frame and binds the parameters.</summary>
    /// <param name="state">The program's state.</param>
    /// <param name="parameters">The parameters.</param>
    /// <param name="values">The arguments' values, already checked against the parameters' types.</param>
    /// <exception cref="DslRuntimeException">Two parameters have the same name.</exception>
    public static void Enter(DslState state, IReadOnlyList<DslParameter> parameters, IReadOnlyList<MillerValue> values)
    {
        state.Locals.PushFrameSet();
        state.PushCapturesFrame();
        for (int position = 0; position < values.Count; position++)
        {
            state.Locals.DefineTyped(parameters[position].Name, parameters[position].TypeName, values[position]);
        }
    }

    /// <summary>Leaves the frame.</summary>
    /// <param name="state">The program's state.</param>
    public static void Leave(DslState state)
    {
        state.PopCapturesFrame();
        state.Locals.PopFrameSet();
    }
}
