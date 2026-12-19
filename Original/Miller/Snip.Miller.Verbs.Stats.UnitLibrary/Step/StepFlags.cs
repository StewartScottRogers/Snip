using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Parsing;

namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>The flags of <c>mlr step</c>: <c>-a</c>, <c>-f</c>, <c>-g</c>, <c>-d</c> and <c>-o</c>, each adding to what earlier uses gave, and <c>-F</c>.</summary>
internal sealed class StepFlags : IVerbFlags
{
    private readonly List<StepperSpec> steppers = [];
    private readonly List<string> valueFieldNames = [];
    private readonly List<string> groupByFieldNames = [];
    private readonly List<string> alphaTexts = [];
    private readonly List<string> ewmaSuffixes = [];

    /// <inheritdoc/>
    public void Apply(string flag, VerbArgumentCursor cursor)
    {
        switch (flag)
        {
            case "-a":
                this.AddSteppers(cursor, cursor.ReadStringList(flag));
                break;
            case "-f":
                this.valueFieldNames.AddRange(cursor.ReadStringList(flag));
                break;
            case "-g":
                this.groupByFieldNames.AddRange(cursor.ReadStringList(flag));
                break;
            case "-d":
                this.alphaTexts.AddRange(cursor.ReadStringList(flag));
                break;
            case "-o":
                this.ewmaSuffixes.AddRange(cursor.ReadStringList(flag));
                break;
            case "-F":
                break;
            default:
                throw cursor.NotRecognized(flag);
        }
    }

    /// <inheritdoc/>
    public IRecordTransformer Build()
    {
        if (this.steppers.Count == 0 || this.valueFieldNames.Count == 0)
        {
            throw new VerbFlagException("mlr step: -a and -f are both required arguments");
        }

        if (this.alphaTexts.Count != 0 && this.ewmaSuffixes.Count != 0 && this.alphaTexts.Count != this.ewmaSuffixes.Count)
        {
            throw new VerbFlagException("mlr step: If -d and -o are provided, their values must have the same length");
        }

        return new StepTransformer(new StepSettings(this.steppers, this.valueFieldNames, this.groupByFieldNames, this.alphaTexts, this.ewmaSuffixes));
    }

    private void AddSteppers(VerbArgumentCursor cursor, IReadOnlyList<string> names)
    {
        foreach (string name in names)
        {
            StepperSpec spec = StepperSpec.Parse(name, out string errorMessage) ?? throw cursor.Error(errorMessage);
            this.steppers.Add(spec);
        }
    }
}
