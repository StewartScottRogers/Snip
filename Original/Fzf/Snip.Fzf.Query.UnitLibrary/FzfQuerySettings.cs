using Snip.Fzf.Algorithm;
using Snip.Fzf.Options;

namespace Snip.Fzf.Query;

/// <summary>The options that decide how fzf parses a query and matches candidates against it.</summary>
public sealed record FzfQuerySettings
{
    /// <summary>Gets a value indicating whether a plain term is fuzzy; <see langword="false"/> under <c>-e</c>/<c>--exact</c>.</summary>
    public bool Fuzzy { get; init; } = true;

    /// <summary>Gets the fuzzy algorithm (<c>--algo</c>).</summary>
    public FzfFuzzyAlgorithm FuzzyAlgorithm { get; init; } = FzfFuzzyAlgorithm.V2;

    /// <summary>Gets a value indicating whether the extended search syntax applies; <see langword="false"/> under <c>+x</c>/<c>--no-extended</c>.</summary>
    public bool Extended { get; init; } = true;

    /// <summary>Gets the case mode (<c>-i</c>, <c>+i</c>, <c>--smart-case</c>).</summary>
    public FzfCaseMode CaseMode { get; init; } = FzfCaseMode.Smart;

    /// <summary>Gets a value indicating whether Latin letters are folded to their base letters; <see langword="false"/> under <c>--literal</c>.</summary>
    public bool Normalize { get; init; } = true;

    /// <summary>Gets a value indicating whether the algorithms scan forward; <see langword="false"/> when <c>end</c> or <c>pathname</c> is the first of the <c>begin</c>, <c>end</c> and <c>pathname</c> tiebreaks.</summary>
    public bool Forward { get; init; } = true;

    /// <summary>Gets a value indicating whether a match reports the matched runes' positions.</summary>
    public bool WithPositions { get; init; }

    /// <summary>Gets the scoring scheme (<c>--scheme</c>).</summary>
    public ScoringScheme Scheme { get; init; } = ScoringScheme.FromName("default")!;

    /// <summary>Gets the fields a term may match (<c>-n</c>/<c>--nth</c>); empty matches the whole candidate.</summary>
    public IReadOnlyList<FzfFieldRange> Nth { get; init; } = [];

    /// <summary>Gets how a candidate is split into fields for <see cref="Nth"/> (<c>-d</c>/<c>--delimiter</c>).</summary>
    public FzfFieldDelimiter Delimiter { get; init; } = FzfFieldDelimiter.Awk;

    /// <summary>
    /// The settings fzf's options give. The match direction follows the first <c>begin</c>, <c>end</c> or <c>pathname</c> tiebreak, as in
    /// fzf; positions are always computed, since ranking uses the backtraced match start (ADR-0049).
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The settings.</returns>
    public static FzfQuerySettings From(FzfOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new FzfQuerySettings
        {
            Fuzzy = !options.Exact,
            FuzzyAlgorithm = options.Algorithm == FzfAlgorithm.V1 ? FzfFuzzyAlgorithm.V1 : FzfFuzzyAlgorithm.V2,
            Extended = options.Extended,
            CaseMode = options.CaseMode,
            Normalize = !options.Literal,
            Forward = options.Tiebreak.FirstOrDefault(tiebreak => tiebreak is FzfTiebreak.Begin or FzfTiebreak.End or FzfTiebreak.Pathname) is not (FzfTiebreak.End or FzfTiebreak.Pathname),
            WithPositions = true,
            Scheme = ScoringScheme.FromName(options.Scheme.ToString().ToLowerInvariant())!,
            Nth = options.Nth,
            Delimiter = FzfFieldDelimiter.FromOption(options.Delimiter),
        };
    }
}
