using Snip.Fzf.Options;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// Decides when the finder shows itself, as fzf 0.76.0's coordinator does (<c>determine</c> in <c>src/core.go</c>): at once,
/// or with <c>--select-1</c>, <c>--exit-0</c>, <c>--sync</c> or a height that follows the candidates only when enough is known,
/// and not at all when <c>--select-1</c> or <c>--exit-0</c> settles the outcome first.
/// </summary>
/// <param name="options">The parsed options.</param>
/// <param name="mostItems">How many results fit a height that follows the candidates, or <see langword="null"/> for any other height.</param>
internal sealed class FzfStartDecision(FzfOptions options, int? mostItems)
{
    private readonly bool waitsForResults = options.Select1 || options.Exit0 || options.Sync;

    /// <summary>Gets a value indicating whether nothing has to be waited for.</summary>
    public bool StartsAtOnce => !waitsForResults && mostItems is null;

    /// <summary>What new candidates mean for a finder that has not started.</summary>
    /// <param name="itemCount">How many candidates there are.</param>
    /// <param name="isComplete">Whether every one has been read.</param>
    /// <returns>The choice.</returns>
    public FzfStartChoice OnCandidates(int itemCount, bool isComplete) =>
        waitsForResults ? FzfStartChoice.Wait : StartIfHeightIsKnown(itemCount, isComplete);

    /// <summary>What new results mean for a finder that has not started.</summary>
    /// <param name="matchCount">How many candidates match.</param>
    /// <param name="itemCount">How many candidates there are.</param>
    /// <param name="isComplete">Whether every candidate has been read and searched.</param>
    /// <returns>The choice.</returns>
    public FzfStartChoice OnResults(int matchCount, int itemCount, bool isComplete)
    {
        if (!waitsForResults)
        {
            return FzfStartChoice.Wait;
        }

        if (NeedsPicking(matchCount))
        {
            return StartIfHeightIsKnown(itemCount, isComplete);
        }

        if (!isComplete)
        {
            return FzfStartChoice.Wait;
        }

        return IsSettled(matchCount) ? FzfStartChoice.PrintAndEnd : StartIfHeightIsKnown(itemCount, isComplete);
    }

    private bool NeedsPicking(int matchCount) => options.Select1 ? matchCount > 1 : options.Exit0 && matchCount > 0;

    private bool IsSettled(int matchCount) => matchCount == 0 ? options.Exit0 : options.Select1 && matchCount == 1;

    private FzfStartChoice StartIfHeightIsKnown(int itemCount, bool isComplete) =>
        isComplete || itemCount >= (mostItems ?? 0) ? FzfStartChoice.Start : FzfStartChoice.Wait;
}
