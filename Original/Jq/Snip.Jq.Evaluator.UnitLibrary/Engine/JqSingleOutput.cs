namespace Snip.Jq.Evaluator.Engine;

/// <summary>A generator with exactly one output, known already (<c>.</c>, a constant, a variable).</summary>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="value">The output.</param>
internal sealed class JqSingleOutput<T>(T value) : JqGenerator<T>
{
    /// <summary>Gets the output.</summary>
    public T Value { get; } = value;

    /// <inheritdoc/>
    public override JqStep<T> Next() => JqStep<T>.YieldLast(Value);
}
