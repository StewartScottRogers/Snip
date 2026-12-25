namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// One step of a <see cref="JqGenerator{T}"/>: an output, the end, an error, or something else to run.
/// </summary>
/// <typeparam name="T">The kind of output: a value, a value with its tracked path, or a scope.</typeparam>
internal readonly struct JqStep<T>
{
    // What the kind says it is: a generator, the driver awaited, or the error raised.
    private readonly object? operand;

    private JqStep(JqStepKind kind, T? value, object? operand)
    {
        Kind = kind;
        Value = value;
        this.operand = operand;
    }

    /// <summary>Gets the step that ends a generator.</summary>
    public static JqStep<T> Done => default;

    /// <summary>Gets what the driver is asked to do.</summary>
    public JqStepKind Kind { get; }

    /// <summary>Gets the output, for <see cref="JqStepKind.Yield"/> and <see cref="JqStepKind.YieldLast"/>.</summary>
    public T? Value { get; }

    /// <summary>Gets the generator to run, for <see cref="JqStepKind.Push"/> and <see cref="JqStepKind.Tail"/>.</summary>
    public JqGenerator<T> Generator => (JqGenerator<T>)operand!;

    /// <summary>Gets the driver to run first, for <see cref="JqStepKind.Await"/>.</summary>
    public JqDriver Source => (JqDriver)operand!;

    /// <summary>Gets the error, for <see cref="JqStepKind.Raise"/>.</summary>
    public JqError Error => (JqError)operand!;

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

    /// <summary>Gets a step that runs a source to its next result, then resumes this generator to take it.</summary>
    public static JqStep<T> Await(JqDriver source) => new(JqStepKind.Await, default, source);

    /// <summary>Gets a step that raises a jq error, as throwing it does, without the cost of an exception when it is recovered nearby.</summary>
    public static JqStep<T> Raise(JqError error) => new(JqStepKind.Raise, default, error);
}
