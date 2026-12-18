using System.Text.RegularExpressions;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Parsing;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Stats1;

/// <summary>
/// The flags of <c>mlr stats1</c>: <c>-a</c>, <c>-f</c>, <c>-g</c>, <c>--fr</c>, <c>--fx</c>,
/// <c>--gr</c>, <c>--gx</c>, <c>--grfx</c>, <c>-i</c>, <c>-s</c>, <c>-w</c>, <c>-S</c> and <c>-F</c>.
/// </summary>
internal sealed class Stats1Flags : IVerbFlags
{
    private IReadOnlyList<string> accumulatorNames = [];
    private IReadOnlyList<string> valueFieldNames = [];
    private IReadOnlyList<string> groupByFieldNames = [];
    private bool valueRegexes;
    private bool groupByRegexes;
    private bool invertValueRegexes;
    private bool invertGroupByRegexes;
    private bool interpolate;
    private bool iterative;
    private long windowSize;

    /// <inheritdoc/>
    public void Apply(string flag, VerbArgumentCursor cursor)
    {
        switch (flag)
        {
            case "-a":
                this.accumulatorNames = cursor.ReadStringList(flag);
                break;
            case "-f" or "--fr" or "--fx":
                this.valueFieldNames = cursor.ReadStringList(flag);
                this.valueRegexes |= flag != "-f";
                this.invertValueRegexes |= flag == "--fx";
                break;
            case "-g" or "--gr" or "--gx":
                this.groupByFieldNames = cursor.ReadStringList(flag);
                this.groupByRegexes |= flag != "-g";
                this.invertGroupByRegexes |= flag == "--gx";
                break;
            case "--grfx":
                this.ApplyGroupByRegexWithInvertedValueRegex(cursor.ReadStringList(flag));
                break;
            default:
                this.ApplySwitch(flag, cursor);
                break;
        }
    }

    /// <inheritdoc/>
    public IRecordTransformer Build()
    {
        VerbFlagException.ThrowUnless(this.accumulatorNames.Count != 0, "mlr stats1: -a option is required");
        VerbFlagException.ThrowUnless(this.valueFieldNames.Count != 0, "mlr stats1: -f option is required");
        VerbFlagException.ThrowUnless(!this.iterative || this.windowSize == 0, "mlr stats1: -s and -w may not be used together");
        VerbFlagException.ThrowUnlessKnown("stats1", this.accumulatorNames, Stats1AccumulatorFactory.IsKnown);
        FieldNameMatcher? groupByMatcher = this.groupByRegexes ? Compile(this.groupByFieldNames, this.invertGroupByRegexes) : null;
        FieldNameMatcher? valueMatcher = this.valueRegexes ? Compile(this.valueFieldNames, this.invertValueRegexes) : null;
        return new Stats1Transformer(new Stats1Settings(
            this.accumulatorNames, this.valueFieldNames, this.groupByFieldNames, valueMatcher, groupByMatcher, this.interpolate, this.iterative, this.windowSize));
    }

    private static FieldNameMatcher Compile(IReadOnlyList<string> regexTexts, bool invert)
    {
        List<Regex> regexes = [];
        foreach (string regexText in regexTexts)
        {
            if (!MillerRegex.TryCompile(regexText, out Regex regex, out string errorText))
            {
                throw new VerbFlagException($"mlr: error parsing regexp: {errorText}");
            }

            regexes.Add(regex);
        }

        return new FieldNameMatcher(regexes, invert);
    }

    private void ApplyGroupByRegexWithInvertedValueRegex(IReadOnlyList<string> regexTexts)
    {
        this.valueRegexes = true;
        this.groupByRegexes = true;
        this.invertValueRegexes = true;
        this.valueFieldNames = regexTexts;
        this.groupByFieldNames = regexTexts;
    }

    private void ApplySwitch(string flag, VerbArgumentCursor cursor)
    {
        switch (flag)
        {
            case "-i":
                this.interpolate = true;
                break;
            case "-s":
                this.iterative = true;
                break;
            case "-w":
                this.windowSize = cursor.ReadInt(flag);
                if (this.windowSize < 1)
                {
                    throw new VerbFlagException($"mlr stats1: -w argument must be positive; got {this.windowSize}");
                }

                break;
            case "-S" or "-F":
                break;
            default:
                throw cursor.NotRecognized(flag);
        }
    }
}
