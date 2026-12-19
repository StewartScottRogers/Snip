using System.Text.RegularExpressions;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats.Stats1;

namespace Snip.Miller.Verbs.Stats.MergeFields;

/// <summary>
/// mlr 6.24.0's <c>merge-fields</c>: stats1's accumulators computed across fields within each
/// record. With <c>-f</c> or <c>-r</c> the chosen fields give <c>{basename}_{accumulator}</c>; with
/// <c>-c</c> fields are merged by the name left after removing the matched text. The merged fields
/// are removed unless <c>-k</c>; empty values are removed but not counted.
/// </summary>
internal sealed class MergeFieldsTransformer : IRecordTransformer
{
    private readonly MergeFieldsSettings settings;
    private readonly Stats1AccumulatorFactory factory = new();
    private readonly List<(string OutputFieldName, IStats1Accumulator Accumulator)> fixedAccumulators;

    /// <summary>Initializes a new instance of the <see cref="MergeFieldsTransformer"/> class.</summary>
    /// <param name="settings">What the flags asked for.</param>
    public MergeFieldsTransformer(MergeFieldsSettings settings)
    {
        this.settings = settings;
        this.fixedAccumulators = this.MakeAccumulators(settings.OutputFieldBasename);
    }

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        switch (this.settings.Mode)
        {
            case MergeMode.ByNameList:
                this.MergeByNameList(record);
                break;
            case MergeMode.ByNameRegex:
                this.MergeByNameRegex(record);
                break;
            default:
                this.MergeByCollapsing(record);
                break;
        }

        sink.Emit(record);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private static void PutOutputs(MillerMap record, IEnumerable<(string OutputFieldName, IStats1Accumulator Accumulator)> accumulators)
    {
        foreach ((string outputFieldName, IStats1Accumulator accumulator) in accumulators)
        {
            record.Put(outputFieldName, accumulator.Emit());
        }
    }

    // As Miller's ordered map, a name given twice keeps its first place and its last accumulator.
    private List<(string OutputFieldName, IStats1Accumulator Accumulator)> MakeAccumulators(string valueFieldName)
    {
        List<(string OutputFieldName, IStats1Accumulator Accumulator)> accumulators = [];
        foreach (string accumulatorName in this.settings.AccumulatorNames)
        {
            string outputFieldName = valueFieldName + "_" + accumulatorName;
            IStats1Accumulator accumulator = this.factory.Make(accumulatorName, string.Empty, valueFieldName, this.settings.Interpolate);
            int existing = accumulators.FindIndex(entry => entry.OutputFieldName == outputFieldName);
            if (existing >= 0)
            {
                accumulators[existing] = (outputFieldName, accumulator);
            }
            else
            {
                accumulators.Add((outputFieldName, accumulator));
            }
        }

        return accumulators;
    }

    private void Merge(MillerMap record, string fieldName, IEnumerable<IStats1Accumulator> accumulators)
    {
        MillerValue value = record.Get(fieldName);
        if (value.Kind != MillerValueKind.Empty)
        {
            foreach (IStats1Accumulator accumulator in accumulators)
            {
                accumulator.Ingest(value);
            }
        }

        if (!this.settings.KeepInputFields)
        {
            record.Remove(fieldName);
        }
    }

    private void MergeByNameList(MillerMap record)
    {
        this.fixedAccumulators.ForEach(entry => entry.Accumulator.Reset());
        foreach (string fieldName in this.settings.ValueFieldNames.Where(record.Contains))
        {
            this.Merge(record, fieldName, this.fixedAccumulators.Select(entry => entry.Accumulator));
        }

        PutOutputs(record, this.fixedAccumulators);
    }

    private void MergeByNameRegex(MillerMap record)
    {
        this.fixedAccumulators.ForEach(entry => entry.Accumulator.Reset());
        foreach (string fieldName in record.Names.ToList().Where(name => this.settings.Regexes.Any(regex => regex.IsMatch(name))))
        {
            this.Merge(record, fieldName, this.fixedAccumulators.Select(entry => entry.Accumulator));
        }

        PutOutputs(record, this.fixedAccumulators);
    }

    private void MergeByCollapsing(MillerMap record)
    {
        this.factory.Reset();
        List<string> shortNames = [];
        Dictionary<string, List<(string OutputFieldName, IStats1Accumulator Accumulator)>> byShortName = new(StringComparer.Ordinal);
        foreach (string fieldName in record.Names.ToList())
        {
            Regex? regex = this.settings.Regexes.FirstOrDefault(candidate => candidate.IsMatch(fieldName));
            if (regex is null)
            {
                continue;
            }

            string shortName = regex.Replace(fieldName, string.Empty, 1);
            if (!byShortName.TryGetValue(shortName, out List<(string OutputFieldName, IStats1Accumulator Accumulator)>? accumulators))
            {
                accumulators = this.MakeAccumulators(shortName);
                byShortName.Add(shortName, accumulators);
                shortNames.Add(shortName);
            }

            this.Merge(record, fieldName, accumulators.Select(entry => entry.Accumulator));
        }

        foreach (string shortName in shortNames)
        {
            PutOutputs(record, byShortName[shortName]);
        }
    }
}
