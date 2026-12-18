namespace Snip.Jq.Evaluator.Engine;

/// <summary>A generator with no outputs, as jq's <c>empty</c>.</summary>
/// <typeparam name="T">The kind of output.</typeparam>
internal sealed class JqNoOutputs<T> : JqGenerator<T>
{
    /// <summary>Gets the one instance; it holds no state.</summary>
    public static JqNoOutputs<T> Instance { get; } = new();

    /// <inheritdoc/>
    public override JqStep<T> Next() => JqStep<T>.Done;
}
