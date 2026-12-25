using System.Text.RegularExpressions;
using Snip.Cancellation;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// Asks a .NET regular expression a question that may take for ever. .NET stops a match at a time limit but knows no cancellation. So a run
/// that can be cancelled asks with a limit of a moment, which nearly every match keeps. After that it asks again on a thread of its own,
/// each time with twice the limit, and leaves the thread behind when it is cancelled: the match then ends at its limit (ADR-0439).
/// </summary>
internal static class JqRegexPatience
{
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    /// <summary>The most .NET takes as a limit.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromMilliseconds(int.MaxValue - 1);

    /// <summary>Gets the limit to compile a pattern with: none for a run that nothing can cancel.</summary>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The limit.</returns>
    public static TimeSpan FirstLimit(CancellationToken cancellation) => cancellation.CanBeCanceled ? Moment : Regex.InfiniteMatchTimeout;

    /// <summary>Asks a pattern a question.</summary>
    /// <typeparam name="T">The answer.</typeparam>
    /// <param name="regex">The pattern.</param>
    /// <param name="question">The question, which is asked again when it took too long.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public static T Ask<T>(JqCompiledRegex regex, Func<JqCompiledRegex, T> question, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        try
        {
            return question(regex);
        }
        catch (RegexMatchTimeoutException)
        {
            return AskAgain(regex, question, cancellation);
        }
    }

    private static T AskAgain<T>(JqCompiledRegex regex, Func<JqCompiledRegex, T> question, CancellationToken cancellation)
    {
        using CancellableCalls calls = new(cancellation);
        while (true)
        {
            regex = regex.WithLimit(regex.Limit < Longest / 2 ? regex.Limit * 2 : Longest);
            JqCompiledRegex patient = regex;
            try
            {
                return calls.Call(() => question(patient));
            }
            catch (RegexMatchTimeoutException)
            {
                // It may only need longer.
            }
        }
    }
}
