namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// jq-1.8.2's limit on how deep an operation goes into a value or along a path: comparing, testing equality or
/// containment, merging objects and editing at a path each refuse to go past it with a jq error of their own. Those
/// walks keep their place on a heap stack, so the limit is reached on a thread with any stack size.
/// </summary>
internal static class JqDepthLimit
{
    /// <summary>The deepest level still answered; the values given are level 0, and a path has at most this many keys.</summary>
    public const int Maximum = 10000;

    /// <summary>Raises a jq error when a level or a path length is past <see cref="Maximum"/>.</summary>
    /// <param name="depth">The level or the path length.</param>
    /// <param name="message">jq's message for the operation.</param>
    public static void Check(int depth, string message)
    {
        if (depth > Maximum)
        {
            throw new JqError(message);
        }
    }
}
