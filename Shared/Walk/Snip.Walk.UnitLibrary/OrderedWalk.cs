namespace Snip.Walk;

/// <summary>Walks depth first on the calling thread, each directory before its contents.</summary>
internal static class OrderedWalk
{
    /// <summary>Walks every tree under <paramref name="roots"/>, one after the other.</summary>
    public static void Run(WalkSteps steps, IEnumerable<WalkCandidate> roots)
    {
        Stack<WalkCandidate> waiting = new(roots.Reverse());
        while (!steps.IsStopped && waiting.TryPop(out WalkCandidate candidate))
        {
            if (steps.Visit(candidate) is WalkedDirectory directory)
            {
                foreach (WalkCandidate child in Enumerable.Reverse(steps.List(directory)))
                {
                    waiting.Push(child);
                }
            }
        }
    }
}
