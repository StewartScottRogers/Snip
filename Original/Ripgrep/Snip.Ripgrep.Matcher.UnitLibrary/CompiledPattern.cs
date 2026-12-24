using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// The compiled expression of a matcher (ADR-0301). .NET's engine that does not backtrack takes time linear in the text, as ripgrep's
/// does, and always tells rightly whether something matches, but for a few patterns, such as <c>c?b</c> on <c>abb</c>, it passes over
/// the leftmost match. So where a match is comes from the engine that backtracks, until one search with it takes too long.
/// </summary>
internal sealed class CompiledPattern
{
    private const string Pcre2LimitExceeded = "PCRE2: error matching: match limit exceeded";

    private readonly Regex backtracking;
    private readonly Regex? linear;
    private readonly bool isPcre2;
    private volatile bool usesLinearOnly;

    /// <summary>Compiles an expression.</summary>
    /// <param name="expression">The .NET expression.</param>
    /// <param name="options">Its options.</param>
    /// <param name="settings">Whether it was written for <c>-P</c>, whose captures and limits are a backtracking engine's, and the time limits.</param>
    /// <param name="groupNumbers">The numbers of the named groups, when the expression does not name them itself.</param>
    public CompiledPattern(string expression, RegexOptions options, MatcherOptions settings, IReadOnlyDictionary<string, int>? groupNumbers = null)
    {
        GroupNumbers = groupNumbers;
        isPcre2 = settings.Pcre2;
        linear = isPcre2 ? null : CompileLinear(expression, options);
        backtracking = new Regex(expression, options, linear is null ? settings.BacktrackingLimit : settings.LinearFallbackLimit);
    }

    /// <summary>The numbers of the named groups; null when the expression names them itself.</summary>
    public IReadOnlyDictionary<string, int>? GroupNumbers { get; }

    /// <summary>Whether anything in <paramref name="text"/> matches.</summary>
    /// <param name="text">The text.</param>
    /// <exception cref="PatternTimeoutException">The search took too long.</exception>
    public bool IsMatch(string text) => linear?.IsMatch(text) ?? Search(regex => regex.Match(text)).Success;

    /// <summary>The leftmost match at or after <paramref name="start"/>; what is before it is seen by <c>^</c> and <c>\b</c>.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternTimeoutException">The search took too long.</exception>
    public Match FindInContext(string text, int start) => Search(regex => regex.Match(text, start));

    /// <summary>The leftmost match at or after <paramref name="start"/>, as if the text began there.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternTimeoutException">The search took too long.</exception>
    public Match FindInRest(string text, int start) => Search(regex => regex.Match(text, start, text.Length - start));

    /// <summary>Compiles for the engine that does not backtrack; null when the expression has a look-around or is too large for it.</summary>
    private static Regex? CompileLinear(string expression, RegexOptions options)
    {
        try
        {
            return new Regex(expression, options | RegexOptions.NonBacktracking);
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    private Match Search(Func<Regex, Match> find)
    {
        if (!usesLinearOnly)
        {
            try
            {
                return find(backtracking);
            }
            catch (RegexMatchTimeoutException timeout) when (linear is null)
            {
                throw GaveUp(timeout);
            }
            catch (RegexMatchTimeoutException)
            {
                usesLinearOnly = true;
            }
        }

        return find(linear!);
    }

    private PatternTimeoutException GaveUp(RegexMatchTimeoutException timeout) => new(
        isPcre2
            ? Pcre2LimitExceeded
            : string.Create(CultureInfo.InvariantCulture, $"the pattern needs backtracking, and one search with it took longer than {timeout.MatchTimeout.TotalSeconds} seconds"),
        timeout);
}
