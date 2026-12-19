using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Parsing;

namespace Snip.Miller.Verbs.Stats.Top;

/// <summary>The flags of <c>mlr top</c>: <c>-n</c>, <c>-f</c>, <c>-g</c>, <c>-a</c>, <c>--max</c>, <c>--min</c>, <c>-F</c> and <c>-o</c>.</summary>
internal sealed class TopFlags : IVerbFlags
{
    private long topCount = 1;
    private IReadOnlyList<string>? valueFieldNames;
    private IReadOnlyList<string> groupByFieldNames = [];
    private bool showFullRecords;
    private bool keepLargest = true;
    private string outputFieldName = "top_idx";

    /// <inheritdoc/>
    public void Apply(string flag, VerbArgumentCursor cursor)
    {
        switch (flag)
        {
            case "-n":
                this.topCount = cursor.ReadInt(flag);
                break;
            case "-f":
                this.valueFieldNames = cursor.ReadStringList(flag);
                break;
            case "-g":
                this.groupByFieldNames = cursor.ReadStringList(flag);
                break;
            case "-a":
                this.showFullRecords = true;
                break;
            case "--max" or "--min":
                this.keepLargest = flag == "--max";
                break;
            case "-F":
                break;
            case "-o":
                this.outputFieldName = cursor.ReadString(flag);
                break;
            default:
                throw cursor.NotRecognized(flag);
        }
    }

    /// <inheritdoc/>
    public IRecordTransformer Build()
    {
        if (this.valueFieldNames is null)
        {
            throw new VerbFlagException("mlr top: -f field names required");
        }

        if (this.valueFieldNames.Count > 1 && this.showFullRecords)
        {
            throw new VerbFlagException("mlr top: -a (full records) incompatible with multiple -f fields");
        }

        return new TopTransformer(new TopSettings(this.topCount, this.valueFieldNames, this.groupByFieldNames, this.showFullRecords, this.keepLargest, this.outputFieldName));
    }
}
