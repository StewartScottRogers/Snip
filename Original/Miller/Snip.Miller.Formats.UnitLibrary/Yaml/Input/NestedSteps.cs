using System.Collections;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>
/// Runs a method that calls itself with its open calls kept on the heap, so untrusted text nested tens of thousands of
/// levels deep cannot overflow the call stack. Each call is an iterator that yields the call it wants run before it
/// goes on, or <see langword="null"/> when there is nothing to run.
/// </summary>
internal static class NestedSteps
{
    /// <summary>Runs a call and every call it yields, innermost first.</summary>
    /// <param name="call">The outermost call, or <see langword="null"/> for none.</param>
    public static void Run(IEnumerator? call)
    {
        Stack<IEnumerator> open = new();
        for (IEnumerator? next = call; next is not null || open.Count > 0; next = Advance(open))
        {
            if (next is not null)
            {
                open.Push(next);
            }
        }
    }

    private static IEnumerator? Advance(Stack<IEnumerator> open)
    {
        if (open.Peek().MoveNext())
        {
            return (IEnumerator?)open.Peek().Current;
        }

        open.Pop();
        return null;
    }
}
