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
    // A driver is null until its generator is first run.
    private readonly JqDriver<JqValue>?[] drivers = new JqDriver<JqValue>?[generators.Count];
    private readonly JqValue[] current = new JqValue[generators.Count];
    private readonly bool[] lasts = new bool[generators.Count];

    // The generator whose next output is needed; when it is done, the next output of the slower one after it.
    private int position = generators.Count - 1;

    /// <inheritdoc/>
    public override JqStep<JqValue[]> Next()
    {
        if (generators.Count == 0)
        {
            return JqStep<JqValue[]>.YieldLast([]);
        }

        while (position < generators.Count)
        {
            JqDriver<JqValue> driver = DriverAtPosition();
            if (!driver.HasResult)
            {
                return JqStep<JqValue[]>.Await(driver);
            }

            if (Take(driver))
            {
                return Combination();
            }
        }

        return JqStep<JqValue[]>.Done;
    }

    /// <inheritdoc/>
    /// <remarks>The generator being run is offered an error first, then the slower ones; the faster ones have ended.</remarks>
    public override JqDriver? Source(int index) => position + index < generators.Count ? drivers[position + index] : null;

    /// <inheritdoc/>
    public override void ResumeAt(int source) => position += source;

    private JqDriver<JqValue> DriverAtPosition() => drivers[position] ??= new JqDriver<JqValue>(generators[position]());

    private JqStep<JqValue[]> Combination() => JqStep<JqValue[]>.Yield([.. current], Array.TrueForAll(lasts, last => last));

    // Takes the result at the position: an output starts the faster generators over, or completes a combination.
    private bool Take(JqDriver<JqValue> driver)
    {
        if (!driver.TryTake(out JqValue? value, out lasts[position]))
        {
            position++;
            return false;
        }

        current[position] = value;
        if (position == 0)
        {
            return true;
        }

        position--;
        drivers[position] = null;
        return false;
    }
}
