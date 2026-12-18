using System.Text.RegularExpressions;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Parsing;
using Snip.Miller.Verbs.Stats.Stats1;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.MergeFields;

/// <summary>The flags of <c>mlr merge-fields</c>: <c>-a</c>, <c>-f</c>, <c>-r</c>, <c>-c</c>, <c>-o</c>, <c>-k</c>, <c>-i</c>, <c>-S</c> and <c>-F</c>.</summary>
internal sealed class MergeFieldsFlags : IVerbFlags
{
    private IReadOnlyList<string> accumulatorNames = [];
    private IReadOnlyList<string> valueFieldNames = [];
    private string outputFieldBasename = string.Empty;
    private MergeMode mode = MergeMode.Unspecified;
    private bool keepInputFields;
    private bool interpolate;

    /// <inheritdoc/>
    public void Apply(string flag, VerbArgumentCursor cursor)
    {
        switch (flag)
        {
            case "-a":
                this.accumulatorNames = cursor.ReadStringList(flag);
                break;
            case "-f" or "-r" or "-c":
                this.valueFieldNames = cursor.ReadStringList(flag);
                this.mode = flag switch
                {
                    "-f" => MergeMode.ByNameList,
                    "-r" => MergeMode.ByNameRegex,
                    _ => MergeMode.ByCollapsing,
                };
                break;
            case "-o":
                this.outputFieldBasename = cursor.ReadString(flag);
                break;
            case "-k":
                this.keepInputFields = true;
                break;
            case "-i":
                this.interpolate = true;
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
        VerbFlagException.ThrowUnless(this.accumulatorNames.Count != 0, "mlr merge-fields: -a option is required");
        VerbFlagException.ThrowUnless(this.valueFieldNames.Count != 0, "mlr merge-fields: -f option is required");
        VerbFlagException.ThrowUnless(
            this.outputFieldBasename.Length != 0 || this.mode == MergeMode.ByCollapsing,
            "mlr merge-fields: -o output field basename required");
        VerbFlagException.ThrowUnlessKnown("merge-fields", this.accumulatorNames, Stats1AccumulatorFactory.IsKnown);
        List<Regex> regexes = [];
        foreach (string regexText in this.valueFieldNames)
        {
            if (!MillerRegex.TryCompile(regexText, out Regex regex, out _))
            {
                throw new VerbFlagException($"mlr merge-fields: cannot compile regex [{regexText}]");
            }

            regexes.Add(regex);
        }

        return new MergeFieldsTransformer(new MergeFieldsSettings(
            this.accumulatorNames, this.valueFieldNames, regexes, this.outputFieldBasename, this.mode, this.interpolate, this.keepInputFields));
    }
}
