namespace Snip.Jq.Evaluator.Engine;

/// <summary>jq's <c>..</c> order, for both evaluation modes, kept off the thread's stack: a value may nest as deep as jq recursion.</summary>
internal static class JqDepthFirst
{
    /// <summary>Gets an item and everything inside it, depth first, parents before children.</summary>
    /// <typeparam name="T">The kind of item.</typeparam>
    /// <param name="root">The item.</param>
    /// <param name="children">Gets the items directly inside one, or none.</param>
    /// <returns>The items, found as they are enumerated.</returns>
    public static IEnumerable<T> Enumerate<T>(T root, Func<T, IEnumerable<T>> children)
    {
        yield return root;
        Stack<IEnumerator<T>> open = new([children(root).GetEnumerator()]);
        while (open.TryPeek(out IEnumerator<T>? siblings))
        {
            if (siblings.MoveNext())
            {
                T item = siblings.Current;
                yield return item;
                open.Push(children(item).GetEnumerator());
            }
            else
            {
                open.Pop();
            }
        }
    }
}
