using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Every combination of several generators' outputs, as jq evaluates a C function's arguments: the last generator
/// varies slowest and the first fastest, each faster one run again for every output of the slower. A combination is
/// the last when every output in it was the last of its generator.
/// </summary>
/// <param name="generators">Makes each generator, once per run.</param>
internal sealed class JqCombinationOutputs(IReadOnlyList<Func<JqGenerator<JqValue>>> generators) : JqGenerator<JqValue[]>
{
    private readonly JqDriver<JqValue>[] drivers = new JqDriver<JqValue>[generators.Count];
    private readonly JqValue[] current = new JqValue[generators.Count];
    private readonly bool[] lasts = new bool[generators.Count];
    private bool started;

    /// <inheritdoc/>
    public override JqStep<JqValue[]> Next()
    {
        if (started)
        {
            return Advance(0);
        }

        started = true;
        return generators.Count == 0 ? JqStep<JqValue[]>.YieldLast([]) : Advance(Open(generators.Count - 1));
    }

    private int Open(int position)
    {
        drivers[position] = new JqDriver<JqValue>(generators[position]());
        return position;
    }

    // Takes the next output at a position; when that generator is done, the next output of the slower one and the
    // faster ones run again. Each position below a new output starts over.
    private JqStep<JqValue[]> Advance(int position)
    {
        while (position < generators.Count)
        {
            if (!drivers[position].TryNext(out JqValue? value, out lasts[position]))
            {
                position++;
                continue;
            }

            current[position] = value;
            if (position == 0)
            {
                return JqStep<JqValue[]>.Yield([.. current], Array.TrueForAll(lasts, last => last));
            }

            position = Open(position - 1);
        }

        return JqStep<JqValue[]>.Done;
    }
}
