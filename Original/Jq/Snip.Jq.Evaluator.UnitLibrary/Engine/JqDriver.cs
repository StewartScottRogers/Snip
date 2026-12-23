using System.Diagnostics.CodeAnalysis;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Runs a <see cref="JqGenerator{T}"/> on a stack kept on the heap, as jq's bytecode interpreter keeps its fork stack:
/// a pushed generator runs on top until it is done, a tail replaces the generator on top, and a jq error, raised here or
/// by whatever consumes the outputs, drops generators from the top until one recovers it. Each output costs one call per generator on top, however deep
/// the jq recursion behind it.
/// </summary>
/// <typeparam name="T">The kind of output.</typeparam>
/// <param name="root">The generator to run.</param>
internal sealed class JqDriver<T>(JqGenerator<T> root)
{
    // The generator on top, and those beneath it (made only when something is pushed, as most drivers never push).
    private JqGenerator<T>? top = root;
    private Stack<JqGenerator<T>>? beneath;

    /// <summary>Gets a generator's outputs as a lazy sequence, for code that enumerates them.</summary>
    public static IEnumerable<T> Outputs(JqGenerator<T> root)
    {
        JqDriver<T> driver = new(root);
        while (driver.TryNext(out T? value, out _))
        {
            yield return value;
        }
    }

    /// <summary>Runs to the next output.</summary>
    /// <param name="value">The output.</param>
    /// <param name="isLast">Whether the generator is known to have no output after this one.</param>
    /// <returns>Whether there was an output.</returns>
    public bool TryNext([MaybeNullWhen(false)] out T value, out bool isLast)
    {
        while (top is not null)
        {
            JqStep<T> step = Step();
            switch (step.Kind)
            {
                case JqStepKind.Yield:
                    value = step.Value!;
                    isLast = false;
                    return true;
                case JqStepKind.YieldLast:
                    Pop();
                    value = step.Value!;
                    isLast = top is null;
                    return true;
                case JqStepKind.Push:
                    (beneath ??= new()).Push(top);
                    top = step.Generator;
                    break;
                case JqStepKind.Tail:
                    top = step.Generator;
                    break;
                default:
                    Pop();
                    break;
            }
        }

        value = default;
        isLast = false;
        return false;
    }

    /// <summary>
    /// Offers the generators still running a jq error raised by whatever consumed the last output, from the top down;
    /// those that do not recover it are dropped.
    /// </summary>
    /// <returns>Whether one recovered it, so that <see cref="TryNext"/> goes on from there.</returns>
    public bool RecoverDownstream(JqError error) => Unwind(error, isDownstream: true);

    private void Pop()
    {
        top = beneath is { Count: > 0 } ? beneath.Pop() : null;
    }

    private JqStep<T> Step()
    {
        while (true)
        {
            JqError raised;
            try
            {
                return top!.Next();
            }
            catch (JqError error)
            {
                raised = error;
            }

            if (!Unwind(raised, isDownstream: false))
            {
                throw raised;
            }
        }
    }

    private bool Unwind(JqError error, bool isDownstream)
    {
        while (top is not null)
        {
            if (top.Recover(error, isDownstream))
            {
                return true;
            }

            Pop();
        }

        return false;
    }
}
