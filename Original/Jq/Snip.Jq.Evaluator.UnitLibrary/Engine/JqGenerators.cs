using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Combinators over jq's generators (lazy sequences of values) that C#'s iterators cannot write inline.
/// </summary>
internal static class JqGenerators
{
    /// <summary>
    /// Yields a generator's outputs until it raises a jq error, then the handler's outputs for that error, and stops.
    /// Errors raised after an output is yielded, by whatever consumes it, are not caught.
    /// </summary>
    public static IEnumerable<JqValue> Catching(IEnumerable<JqValue> source, Func<JqError, IEnumerable<JqValue>> handler)
    {
        using IEnumerator<JqValue> outputs = source.GetEnumerator();
        while (true)
        {
            (bool more, JqError? error) = Advance(outputs);
            if (error is not null)
            {
                foreach (JqValue handled in handler(error))
                {
                    yield return handled;
                }

                yield break;
            }

            if (!more)
            {
                yield break;
            }

            yield return outputs.Current;
        }
    }

    /// <summary>
    /// Yields a generator's outputs until it raises the given label's break error, then stops.
    /// </summary>
    public static IEnumerable<JqValue> UntilBreak(IEnumerable<JqValue> source, JqValue token)
    {
        using IEnumerator<JqValue> outputs = source.GetEnumerator();
        while (AdvanceUnlessBreak(outputs, token))
        {
            yield return outputs.Current;
        }
    }

    /// <summary>
    /// Yields every combination of the generators' outputs, as jq evaluates a C function's arguments: the last
    /// generator varies slowest and the first fastest.
    /// </summary>
    public static IEnumerable<JqValue[]> Combinations(IReadOnlyList<Func<IEnumerable<JqValue>>> generators)
    {
        return CombinationsOf(generators, generators.Count);
    }

    private static IEnumerable<JqValue[]> CombinationsOf(IReadOnlyList<Func<IEnumerable<JqValue>>> generators, int count)
    {
        if (count == 0)
        {
            yield return new JqValue[generators.Count];
            yield break;
        }

        foreach (JqValue last in generators[count - 1]())
        {
            foreach (JqValue[] combination in CombinationsOf(generators, count - 1))
            {
                combination[count - 1] = last;
                yield return combination;
            }
        }
    }

    private static (bool More, JqError? Error) Advance(IEnumerator<JqValue> outputs)
    {
        try
        {
            return (outputs.MoveNext(), null);
        }
        catch (JqError error)
        {
            return (false, error);
        }
    }

    private static bool AdvanceUnlessBreak(IEnumerator<JqValue> outputs, JqValue token)
    {
        try
        {
            return outputs.MoveNext();
        }
        catch (JqError error) when (JqValueOrder.AreEqual(error.Value, token))
        {
            return false;
        }
    }
}
