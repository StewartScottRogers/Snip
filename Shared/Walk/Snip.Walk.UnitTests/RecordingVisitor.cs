using System.Collections.Concurrent;

using Snip.Ignore;

namespace Snip.Walk;

/// <summary>Keeps what a walk shows it, and answers each entry with <paramref name="answer"/>.</summary>
internal sealed class RecordingVisitor(Func<WalkEntry, WalkAction>? answer = null) : IWalkVisitor
{
    public ConcurrentQueue<WalkEntry> Entries { get; } = [];

    public ConcurrentQueue<WalkProblem> Problems { get; } = [];

    public ConcurrentQueue<IgnoreFileError> IgnoreFileErrors { get; } = [];

    /// <summary>The paths visited, in order, separated by <c>/</c> and joined by blanks.</summary>
    public string Paths => string.Join(' ', Entries.Select(entry => entry.Path.Replace('\\', '/')));

    /// <summary>The paths visited, sorted, for a parallel walk.</summary>
    public string SortedPaths => string.Join(' ', Entries.Select(entry => entry.Path.Replace('\\', '/')).Order(StringComparer.Ordinal));

    /// <summary>The problems as <c>path:depth:kind</c>, joined by blanks.</summary>
    public string ProblemSummary => string.Join(' ', Problems.Select(problem => $"{problem.Path.Replace('\\', '/')}:{problem.Depth}:{problem.Kind}"));

    public WalkAction VisitEntry(WalkEntry entry)
    {
        Entries.Enqueue(entry);
        return answer?.Invoke(entry) ?? WalkAction.Continue;
    }

    public void VisitProblem(WalkProblem problem) => Problems.Enqueue(problem);

    public void VisitIgnoreFileError(IgnoreFileError error) => IgnoreFileErrors.Enqueue(error);
}
