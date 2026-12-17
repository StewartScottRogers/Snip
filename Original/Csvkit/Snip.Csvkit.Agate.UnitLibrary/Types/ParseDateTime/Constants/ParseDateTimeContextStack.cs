using System.Runtime.CompilerServices;

namespace Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

/// <summary>
/// parsedatetime 2.6's <c>context.py</c> <c>pdtContextStack</c>: a stack of contexts kept per
/// thread (Python's <c>threading.local</c>), so each thread sees only the contexts it pushed.
/// </summary>
public sealed class ParseDateTimeContextStack
{
    /// <summary>This thread's stacks, one per <see cref="ParseDateTimeContextStack"/>.</summary>
    [ThreadStatic]
    private static ConditionalWeakTable<ParseDateTimeContextStack, List<ParseDateTimeContext>>? threadStacks;

    /// <summary><c>__stack</c>: this thread's list, created empty on first use.</summary>
    private List<ParseDateTimeContext> Stack
    {
        get
        {
            threadStacks ??= [];
            return threadStacks.GetValue(this, static _ => []);
        }
    }

    /// <summary><c>push(ctx)</c>.</summary>
    /// <param name="context">The context to push.</param>
    public void Push(ParseDateTimeContext context) => Stack.Add(context);

    /// <summary><c>pop()</c>: the last context, removed, or <see langword="null"/> (None) when empty.</summary>
    /// <returns>The context popped, or <see langword="null"/>.</returns>
    public ParseDateTimeContext? Pop()
    {
        List<ParseDateTimeContext> stack = Stack;
        if (stack.Count == 0)
        {
            return null;
        }

        ParseDateTimeContext last = stack[^1];
        stack.RemoveAt(stack.Count - 1);
        return last;
    }

    /// <summary><c>last()</c>: the last context, raising <c>RuntimeError('context stack is empty')</c>.</summary>
    /// <returns>The context on top of the stack.</returns>
    /// <exception cref="Csv.PythonException">A <c>RuntimeError</c> when the stack is empty.</exception>
    public ParseDateTimeContext Last()
    {
        List<ParseDateTimeContext> stack = Stack;
        return stack.Count == 0 ? throw new Csv.PythonException("RuntimeError", "context stack is empty") : stack[^1];
    }

    /// <summary><c>isEmpty()</c>.</summary>
    /// <returns>Whether this thread's stack holds no context.</returns>
    public bool IsEmpty() => Stack.Count == 0;
}
