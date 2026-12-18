namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// One step of a <see cref="JqGenerator{T}"/>: an output, the end, or another generator to run.
/// </summary>
/// <typeparam name="T">The kind of output: a value, a value with its tracked path, or a scope.</typeparam>
/// <param name="Kind">What the driver is asked to do.</param>
/// <param name="Value">The output, for <see cref="JqStepKind.Yield"/> and <see cref="JqStepKind.YieldLast"/>.</param>
/// <param name="Generator">The generator to run, for <see cref="JqStepKind.Push"/> and <see cref="JqStepKind.Tail"/>.</param>
internal readonly record struct JqStep<T>(JqStepKind Kind, T? Value, JqGenerator<T>? Generator)
{
    /// <summary>Gets the step that ends a generator.</summary>
    public static JqStep<T> Done => default;

    /// <summary>Gets a step that gives an output, more possibly to follow.</summary>
    public static JqStep<T> Yield(T value) => new(JqStepKind.Yield, value, null);

    /// <summary>Gets a step that gives an output, as either the last or one of several.</summary>
    public static JqStep<T> Yield(T value, bool isLast) => new(isLast ? JqStepKind.YieldLast : JqStepKind.Yield, value, null);

    /// <summary>Gets a step that gives the generator's last output.</summary>
    public static JqStep<T> YieldLast(T value) => new(JqStepKind.YieldLast, value, null);

    /// <summary>Gets a step that runs another generator to its end, then resumes this one.</summary>
    public static JqStep<T> Push(JqGenerator<T> generator) => new(JqStepKind.Push, default, generator);

    /// <summary>Gets a step that replaces this generator with another, whose outputs are all that remain.</summary>
    public static JqStep<T> Tail(JqGenerator<T> generator) => new(JqStepKind.Tail, default, generator);

    /// <summary>Gets a step that runs another generator, in place of this one when nothing of this one follows it.</summary>
    public static JqStep<T> Run(JqGenerator<T> generator, bool isLast) => new(isLast ? JqStepKind.Tail : JqStepKind.Push, default, generator);
}
