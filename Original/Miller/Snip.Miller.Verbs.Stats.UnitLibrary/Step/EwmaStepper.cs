using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Values;

namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>
/// step's <c>ewma</c>: per weight <c>a</c>, <c>{field}_ewma_{suffix}</c> = a times the value plus
/// (1 - a) times the previous average, starting from the first value.
/// </summary>
internal sealed class EwmaStepper : IStepper
{
    private readonly string inputFieldName;
    private readonly MillerValue[] alphas;
    private readonly MillerValue[] oneMinusAlphas;
    private readonly MillerValue[] previous;
    private readonly string[] outputFieldNames;
    private bool havePrevious;

    /// <summary>Initializes a new instance of the <see cref="EwmaStepper"/> class.</summary>
    /// <param name="inputFieldName">The field stepped.</param>
    /// <param name="alphaTexts">The weights as given to <c>-d</c>.</param>
    /// <param name="suffixes">The output suffixes given to <c>-o</c>, or empty to use the weights' texts.</param>
    /// <exception cref="VerbRuntimeException">A weight is not a float, as mlr reports at the first record.</exception>
    public EwmaStepper(string inputFieldName, IReadOnlyList<string> alphaTexts, IReadOnlyList<string> suffixes)
    {
        this.inputFieldName = inputFieldName;
        int count = alphaTexts.Count;
        this.alphas = new MillerValue[count];
        this.oneMinusAlphas = new MillerValue[count];
        this.previous = new MillerValue[count];
        this.outputFieldNames = new string[count];
        IReadOnlyList<string> names = suffixes.Count != 0 ? suffixes : alphaTexts;
        for (int index = 0; index < count; index++)
        {
            if (!GoFloatParser.TryParse(alphaTexts[index], out double alpha))
            {
                throw new VerbRuntimeException($"mlr step: could not parse \"{alphaTexts[index]}\" as floating-point EWMA coefficient.\n", 1);
            }

            this.alphas[index] = MillerValue.FromFloat(alpha);
            this.oneMinusAlphas[index] = MillerValue.FromFloat(1.0 - alpha);
            this.outputFieldNames[index] = inputFieldName + "_ewma_" + names[index];
        }
    }

    /// <inheritdoc/>
    public void Process(RecordWindow window)
    {
        MillerMap? record = window.Get(0);
        if (record is null || !record.Contains(this.inputFieldName))
        {
            return;
        }

        MillerValue value = record.Get(this.inputFieldName);
        for (int index = 0; index < this.alphas.Length; index++)
        {
            MillerValue next = this.havePrevious
                ? MillerArithmetic.Plus(MillerArithmetic.Times(value, this.alphas[index]), MillerArithmetic.Times(this.previous[index], this.oneMinusAlphas[index]))
                : value;
            record.Put(this.outputFieldNames[index], next);
            this.previous[index] = next;
        }

        this.havePrevious = true;
    }

    /// <inheritdoc/>
    public void ClearPrevious()
    {
    }
}
