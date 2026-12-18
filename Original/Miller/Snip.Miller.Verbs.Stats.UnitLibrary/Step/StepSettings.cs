namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>What <c>mlr step</c>'s flags asked for.</summary>
/// <param name="Steppers">The steppers (<c>-a</c>).</param>
/// <param name="ValueFieldNames">The value fields (<c>-f</c>).</param>
/// <param name="GroupByFieldNames">The group-by fields (<c>-g</c>).</param>
/// <param name="AlphaTexts">The EWMA weights (<c>-d</c>), as given.</param>
/// <param name="EwmaSuffixes">The EWMA output suffixes (<c>-o</c>).</param>
internal sealed record StepSettings(
    IReadOnlyList<StepperSpec> Steppers,
    IReadOnlyList<string> ValueFieldNames,
    IReadOnlyList<string> GroupByFieldNames,
    IReadOnlyList<string> AlphaTexts,
    IReadOnlyList<string> EwmaSuffixes);
