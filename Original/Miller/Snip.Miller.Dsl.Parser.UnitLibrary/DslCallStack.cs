using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// Runs the steps of the recursive walks over a Miller DSL program (parsing, checking, printing,
/// compiling and evaluating it) so that depth never overflows the call stack, which .NET cannot catch:
/// a step that finds the current thread's stack nearly full runs on a new thread with a fresh stack while
/// this one waits, and past <see cref="MaximumFreshStacks"/> of them the walk stops with
/// <see cref="DslNestingTooDeepException"/> (ADR-0254).
/// </summary>
public static class DslCallStack
{
    /// <summary>The size of each fresh stack, in bytes. The operating system commits only what is used.</summary>
    public const int FreshStackBytes = 16 * 1024 * 1024;

    /// <summary>How many fresh stacks one walk may stand on at once: 32 MB in all.</summary>
    public const int MaximumFreshStacks = 2;

    /// <summary>How many fresh stacks the walk on this thread stands on, this thread's own included.</summary>
    [ThreadStatic]
    private static int freshStacks;

    /// <summary>Runs a step that gives a result, on a fresh stack when this one is nearly full.</summary>
    /// <typeparam name="TState">What the step needs.</typeparam>
    /// <typeparam name="TResult">What the step gives.</typeparam>
    /// <param name="state">Handed to <paramref name="step"/>, so that it can be a static lambda and allocate nothing.</param>
    /// <param name="step">The step.</param>
    /// <returns>What the step gave; what it throws is thrown here.</returns>
    /// <exception cref="DslNestingTooDeepException">The last fresh stack is nearly full too.</exception>
    public static TResult Run<TState, TResult>(TState state, Func<TState, TResult> step)
    {
        ArgumentNullException.ThrowIfNull(step);
        return RuntimeHelpers.TryEnsureSufficientExecutionStack() ? step(state) : RunOnFreshStack(state, step);
    }

    /// <summary>Runs a step that gives no result, on a fresh stack when this one is nearly full.</summary>
    /// <typeparam name="TState">What the step needs.</typeparam>
    /// <param name="state">Handed to <paramref name="step"/>, so that it can be a static lambda and allocate nothing.</param>
    /// <param name="step">The step; what it throws is thrown here.</param>
    /// <exception cref="DslNestingTooDeepException">The last fresh stack is nearly full too.</exception>
    public static void Run<TState>(TState state, Action<TState> step)
    {
        ArgumentNullException.ThrowIfNull(step);
        if (RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            step(state);
            return;
        }

        RunOnFreshStack((State: state, Step: step), static call =>
        {
            call.Step(call.State);
            return true;
        });
    }

    private static TResult RunOnFreshStack<TState, TResult>(TState state, Func<TState, TResult> step)
    {
        int stacks = freshStacks + 1;
        if (stacks > MaximumFreshStacks)
        {
            throw new DslNestingTooDeepException();
        }

        TResult result = default!;
        ExceptionDispatchInfo? failure = null;
        Thread thread = new(
            () =>
            {
                freshStacks = stacks;
                try
                {
                    result = step(state);
                }
                catch (Exception exception)
                {
                    // Whatever it is, it belongs to the caller: left on this thread it would end the process.
                    failure = ExceptionDispatchInfo.Capture(exception);
                }
            },
            FreshStackBytes)
        {
            IsBackground = true,
        };
        thread.Start();
        thread.Join();
        failure?.Throw();
        return result;
    }
}
