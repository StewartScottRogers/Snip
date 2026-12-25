using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Catalogue;

/// <summary>
/// A builtin function written in C#, called as jq calls a C function: every argument is evaluated against the call's
/// input, and the builtin runs once for each combination of their outputs, the last argument varying slowest.
/// </summary>
public interface IJqBuiltin
{
    /// <summary>
    /// Gets the name a program calls the builtin by.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the number of arguments the builtin takes.
    /// </summary>
    int Arity { get; }

    /// <summary>
    /// Computes the builtin's one output for one combination of argument values.
    /// </summary>
    /// <param name="input">The value the call receives as <c>.</c>.</param>
    /// <param name="arguments">One value per argument, in the order the program wrote them.</param>
    /// <returns>The output.</returns>
    /// <exception cref="Engine.JqError">The builtin raises a jq error.</exception>
    JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments);

    /// <summary>Computes the output in a run that may be cancelled. Only a builtin that may take long looks at it (<see cref="JqCancellableBuiltin"/>).</summary>
    /// <param name="input">The input.</param>
    /// <param name="arguments">The argument values.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The output.</returns>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation) => Invoke(input, arguments);
}
