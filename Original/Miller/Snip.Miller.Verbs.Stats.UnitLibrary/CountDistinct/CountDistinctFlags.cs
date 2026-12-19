using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Parsing;

namespace Snip.Miller.Verbs.Stats.CountDistinct;

/// <summary>The flags of <c>mlr count-distinct</c>: <c>-f</c>, <c>-g</c>, <c>-x</c>, <c>-n</c>, <c>-o</c> and <c>-u</c>.</summary>
internal sealed class CountDistinctFlags : IVerbFlags
{
    private IReadOnlyList<string>? fieldNames;
    private bool invertFieldNames;
    private bool showDistinctCountOnly;
    private string outputFieldName = "count";
    private bool unlashed;

    /// <inheritdoc/>
    public void Apply(string flag, VerbArgumentCursor cursor)
    {
        switch (flag)
        {
            case "-g" or "-f":
                this.fieldNames = cursor.ReadStringList(flag);
                break;
            case "-x":
                this.fieldNames = cursor.ReadStringList(flag);
                this.invertFieldNames = true;
                break;
            case "-n":
                this.showDistinctCountOnly = true;
                break;
            case "-o":
                this.outputFieldName = cursor.ReadString(flag);
                break;
            case "-u":
                this.unlashed = true;
                break;
            default:
                throw cursor.NotRecognized(flag);
        }
    }

    /// <inheritdoc/>
    public IRecordTransformer Build()
    {
        if (this.fieldNames is null)
        {
            throw new VerbFlagException("mlr count-distinct: -g or -x field names required");
        }

        if (this.unlashed && this.showDistinctCountOnly)
        {
            throw new VerbFlagException("mlr count-distinct: -n requires -a (uniqify entire records)");
        }

        CountDistinctFieldChooser chooser = new(this.fieldNames, this.invertFieldNames);
        if (this.unlashed)
        {
            return new CountDistinctUnlashedTransformer(chooser);
        }

        return this.showDistinctCountOnly
            ? new CountDistinctNumberOnlyTransformer(chooser)
            : new CountDistinctTransformer(chooser, this.outputFieldName);
    }
}
