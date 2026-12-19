using System.Text;
using Snip.Fzf.Filter;
using Snip.Fzf.Session.Items;

namespace Snip.Fzf.Session.Matching;

/// <summary>Builds item stores and reads what a matcher published, for the matching tests.</summary>
internal static class MatcherFixture
{
    /// <summary>A store holding <paramref name="lines"/>, read in one chunk.</summary>
    public static FzfItemStore Store(FzfFilterSettings settings, params string[] lines)
    {
        FzfItemStore store = new(settings);
        store.AppendChunk(Records(lines));
        return store;
    }

    /// <summary>The records of <paramref name="lines"/>.</summary>
    public static byte[][] Records(params string[] lines) => [.. lines.Select(Encoding.UTF8.GetBytes)];

    /// <summary>Generated lines <c>item-0</c>, <c>item-1</c>, …, each with a word from a short list, so queries match a fraction.</summary>
    public static string[] Generated(int count, int start = 0)
    {
        string[] words = ["alpha", "beta", "gamma", "delta", "epsilon", "zeta", "eta", "theta", "iota", "kappa"];
        return [.. Enumerable.Range(start, count).Select(number => $"dir{number % 97}/{words[number % words.Length]}-{number}.txt")];
    }

    /// <summary>Every event the matcher has written so far.</summary>
    public static List<FzfMatcherEvent> Drain(FzfMatcher matcher)
    {
        List<FzfMatcherEvent> events = [];
        while (matcher.Events.TryRead(out FzfMatcherEvent? matcherEvent))
        {
            events.Add(matcherEvent);
        }

        return events;
    }

    /// <summary>The result lists among <paramref name="events"/>.</summary>
    public static List<FzfMatchResult> Results(IEnumerable<FzfMatcherEvent> events) =>
        [.. events.OfType<FzfResultsChanged>().Select(changed => changed.Result)];

    /// <summary>The printed text of each entry, in list order.</summary>
    public static string[] Printed(FzfMatchResult result) =>
        [.. result.Items.Select(entry => Encoding.UTF8.GetString([.. entry.Item.Printed]))];

    /// <summary>Waits for the next result list on the thread pool, failing after a minute rather than hanging.</summary>
    public static async Task<FzfMatchResult> NextResultAsync(FzfMatcher matcher)
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromMinutes(1));
        while (true)
        {
            FzfMatcherEvent matcherEvent = await matcher.Events.ReadAsync(timeout.Token);
            if (matcherEvent is FzfResultsChanged changed)
            {
                return changed.Result;
            }
        }
    }
}
