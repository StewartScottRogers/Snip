using System.Text.RegularExpressions;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>Picks the <c>nest</c> transformer its flags name, as Go's <c>NewTransformerNest</c> does.</summary>
internal static class NestTransformers
{
    /// <summary>Makes the transformer.</summary>
    /// <param name="settings">The validated flags.</param>
    /// <returns>The transformer.</returns>
    /// <exception cref="VerbConstructionException">A regex does not compile.</exception>
    public static IRecordTransformer Make(NestSettings settings)
    {
        string fieldSeparator = NestSeparators.FromArgument(settings.NestedFieldSeparator);
        Regex? fieldRegex = settings.IsRegex ? MillerRegex.Compile(NestVerb.Name, settings.FieldName) : null;
        Regex explodedFieldRegex = fieldRegex ?? MillerRegex.Compile(NestVerb.Name, "^" + settings.FieldName + "_[0-9]+$");
        if (settings.IsExplode)
        {
            return MakeExplode(settings, new NestFieldSelector(settings.FieldName, fieldRegex), fieldSeparator);
        }

        return settings.IsAcrossFields
            ? MakeImplodeAcrossFields(settings, fieldRegex, explodedFieldRegex, fieldSeparator)
            : new NestImplodeValuesAcrossRecordsTransformer(settings.FieldName, fieldSeparator);
    }

    private static IRecordTransformer MakeImplodeAcrossFields(NestSettings settings, Regex? fieldRegex, Regex explodedFieldRegex, string fieldSeparator)
    {
        if (fieldRegex is null)
        {
            return new NestImplodeValuesAcrossFieldsTransformer(settings.FieldName, explodedFieldRegex, fieldSeparator);
        }

        string outputName = settings.OutputName.Length == 0 ? settings.FieldName : settings.OutputName;
        return new NestImplodeMatchingFieldsTransformer(outputName, fieldRegex, fieldSeparator);
    }

    private static IRecordTransformer MakeExplode(NestSettings settings, NestFieldSelector selector, string fieldSeparator)
    {
        string pairSeparator = NestSeparators.FromArgument(settings.NestedPairSeparator);
        return (settings.IsPairs, settings.IsAcrossFields) switch
        {
            (true, true) => new NestExplodePairsAcrossFieldsTransformer(selector, fieldSeparator, pairSeparator),
            (true, false) => new NestExplodePairsAcrossRecordsTransformer(selector, fieldSeparator, pairSeparator),
            (false, true) => new NestExplodeValuesAcrossFieldsTransformer(selector, fieldSeparator),
            (false, false) => new NestExplodeValuesAcrossRecordsTransformer(selector, fieldSeparator),
        };
    }
}
