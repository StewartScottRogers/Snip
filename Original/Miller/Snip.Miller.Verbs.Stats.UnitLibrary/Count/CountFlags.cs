using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Parsing;

namespace Snip.Miller.Verbs.Stats.Count;

/// <summary>The flags of <c>mlr count</c>: <c>-g</c>, <c>-n</c> and <c>-o</c>.</summary>
internal sealed class CountFlags : IVerbFlags
{
    private IReadOnlyList<string>? groupByFieldNames;
    private bool showDistinctCountOnly;
    private string outputFieldName = "count";

    /// <inheritdoc/>
    public void Apply(string flag, VerbArgumentCursor cursor)
    {
        switch (flag)
        {
            case "-g":
                this.groupByFieldNames = cursor.ReadStringList(flag);
                break;
            case "-n":
                this.showDistinctCountOnly = true;
                break;
            case "-o":
                this.outputFieldName = cursor.ReadString(flag);
                break;
            default:
                throw cursor.NotRecognized(flag);
        }
    }

    /// <inheritdoc/>
    public IRecordTransformer Build() => new CountTransformer(this.groupByFieldNames, this.showDistinctCountOnly, this.outputFieldName);
}
