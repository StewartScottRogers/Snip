using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Parsing;

namespace Snip.Miller.Verbs.Stats.Stats2;

/// <summary>The flags of <c>mlr stats2</c>: <c>-a</c>, <c>-f</c>, <c>-g</c>, <c>-v</c>, <c>-s</c>, <c>--fit</c>, <c>-S</c> and <c>-F</c>.</summary>
internal sealed class Stats2Flags : IVerbFlags
{
    private IReadOnlyList<string>? accumulatorNames;
    private IReadOnlyList<string>? valueFieldNames;
    private IReadOnlyList<string> groupByFieldNames = [];
    private bool verbose;
    private bool iterative;
    private bool holdAndFit;

    /// <inheritdoc/>
    public void Apply(string flag, VerbArgumentCursor cursor)
    {
        switch (flag)
        {
            case "-a":
                this.accumulatorNames = cursor.ReadStringList(flag);
                break;
            case "-f":
                this.valueFieldNames = cursor.ReadStringList(flag);
                break;
            case "-g":
                this.groupByFieldNames = cursor.ReadStringList(flag);
                break;
            case "-v":
                this.verbose = true;
                break;
            case "-s":
                this.iterative = true;
                break;
            case "--fit":
                this.holdAndFit = true;
                break;
            case "-S" or "-F":
                break;
            default:
                throw cursor.NotRecognized(flag);
        }
    }

    /// <inheritdoc/>
    public IRecordTransformer Build()
    {
        VerbFlagException.ThrowUnless(!this.iterative || !this.holdAndFit, "mlr stats2: cannot combine -I and -H");
        IReadOnlyList<string> accumulatorNames = this.accumulatorNames ?? throw new VerbFlagException("mlr stats2: -a option is required");
        IReadOnlyList<string> valueFieldNames = this.valueFieldNames ?? throw new VerbFlagException("mlr stats2: -f option is required");
        VerbFlagException.ThrowUnless(valueFieldNames.Count % 2 == 0, "mlr stats2: argument to -f must have even number of fields");
        VerbFlagException.ThrowUnlessKnown("stats2", accumulatorNames, Stats2AccumulatorFactory.IsKnown);
        return new Stats2Transformer(new Stats2Settings(accumulatorNames, valueFieldNames, this.groupByFieldNames, this.verbose, this.iterative, this.holdAndFit));
    }
}
