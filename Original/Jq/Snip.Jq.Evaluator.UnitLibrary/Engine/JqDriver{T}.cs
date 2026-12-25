using System.Diagnostics.CodeAnalysis;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Runs a <see cref="JqGenerator{T}"/> on a stack kept on the heap, as jq's bytecode interpreter keeps its fork stack:
/// a pushed generator runs on top until it is done, a tail replaces the generator on top, and a jq error, raised here or
/// by whatever consumes the outputs, drops generators from the top until one recovers it. A generator that needs an
/// output of a source awaits it: the <see cref="JqDriverStack"/> runs the source's driver and then this one again.
/// </summary>
/// <typeparam name="T">The kind of output.</typeparam>
internal sealed class JqDriver<T> : JqDriver
{
    // The generator on top, and those beneath it (made only when something is pushed, as most drivers never push).
    private JqGenerator<T>? top;
    private Stack<JqGenerator<T>>? beneath;
    private T? output;
    private JqDriverResult result;
    private bool entered;

    /// <summary>Initializes a new instance of the <see cref="JqDriver{T}"/> class.</summary>
    /// <param name="root">The generator to run. A single output known already is the result at once, with nothing to run.</param>
    public JqDriver(JqGenerator<T> root)
    {
        if (root is JqSingleOutput<T> single)
        {
            Give(single.Value, JqDriverResult.LastOutput);
            entered = true;
        }
        else
        {
            top = root;
        }
    }

    /// <inheritdoc/>
    public override bool IsDone => top is null;

    /// <summary>Gets a value indicating whether a run left an output, or the end, that has not been taken.</summary>
    public bool HasResult => result != JqDriverResult.None;

    /// <summary>Gets a generator's outputs as a lazy sequence, for the code that starts an evaluation.</summary>
    /// <param name="root">The generator.</param>
    /// <param name="generatorLimit">The most generators alive at once.</param>
    /// <param name="cancellation">Stops the evaluation at its next step.</param>
    public static IEnumerable<T> Outputs(JqGenerator<T> root, int generatorLimit, CancellationToken cancellation = default)
    {
        JqDriver<T> driver = new(root);
        JqDriverStack stack = new(generatorLimit, cancellation);
        while (true)
        {
            if (!driver.HasResult)
            {
                stack.Run(driver);
            }

            if (!driver.TryTake(out T? value, out _))
            {
                yield break;
            }

            yield return value;
        }
    }

    /// <summary>Takes the result a run left.</summary>
    /// <param name="value">The output.</param>
    /// <param name="isLast">Whether the generator is known to have no output after this one.</param>
    /// <returns>Whether there was an output, rather than the end.</returns>
    public bool TryTake([MaybeNullWhen(false)] out T value, out bool isLast)
    {
        bool hasOutput = result != JqDriverResult.End;
        isLast = result == JqDriverResult.LastOutput;
        value = output;
        output = default;
        result = JqDriverResult.None;
        return hasOutput;
    }

    /// <inheritdoc/>
    public override void Enter(JqDriverStack stack)
    {
        if (!entered)
        {
            entered = true;
            stack.CountIn();
        }
    }

    /// <inheritdoc/>
    public override JqDriver? Run(JqDriverStack stack)
    {
        while (top is not null)
        {
            stack.ThrowIfCancelled();
            JqStep<T> step = top.Next();
            switch (step.Kind)
            {
                case JqStepKind.Yield:
                    Give(step.Value!, JqDriverResult.Output);
                    return null;
                case JqStepKind.YieldLast:
                    DropTop(stack);
                    Give(step.Value!, top is null ? JqDriverResult.LastOutput : JqDriverResult.Output);
                    return null;
                case JqStepKind.Await:
                    return step.Source;
                default:
                    Rearrange(step, stack);
                    break;
            }
        }

        result = JqDriverResult.End;
        return null;
    }

    /// <inheritdoc/>
    public override JqDriver? SourceOfTop(int index) => top!.Source(index);

    /// <inheritdoc/>
    public override void ResumeTopAt(int source) => top!.ResumeAt(source);

    /// <inheritdoc/>
    public override bool TopRecovers(JqError error, bool isDownstream) => top!.Recover(error, isDownstream);

    /// <inheritdoc/>
    public override void DropTop(JqDriverStack stack)
    {
        top = beneath is { Count: > 0 } ? beneath.Pop() : null;
        stack.CountOut();
    }

    private void Give(T value, JqDriverResult kind)
    {
        output = value;
        result = kind;
    }

    // The steps that change which generators are on the stack, and give nothing.
    private void Rearrange(JqStep<T> step, JqDriverStack stack)
    {
        switch (step.Kind)
        {
            case JqStepKind.Push:
                (beneath ??= new()).Push(top!);
                top = step.Generator;
                stack.CountIn();
                break;
            case JqStepKind.Tail:
                top = step.Generator;
                break;
            case JqStepKind.Raise:
                Raise(step.Error, stack);
                break;
            default:
                DropTop(stack);
                break;
        }
    }

    private void Raise(JqError error, JqDriverStack stack)
    {
        if (!stack.Recovers(this, error))
        {
            throw error;
        }
    }
}
