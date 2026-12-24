using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Ripgrep.Matcher.Pcre2;
using Snip.Ripgrep.Matcher.Simulation;

namespace Snip.Ripgrep.Matcher;

/// <summary>
/// The compiled expression of a matcher (ADR-0301). .NET's engine that does not backtrack takes time linear in the text, as ripgrep's
/// does, and always tells rightly whether something matches, but for a few patterns, such as <c>c?b</c> on <c>abb</c>, it passes over
/// the leftmost match. So where a match is comes from the engine that backtracks, until one search with it takes too long. For the few
/// expressions that repeat what can match no text both are wrong, and <see cref="SimulatedPattern"/> does it all.
/// </summary>
internal sealed class CompiledPattern
{
    private const string Pcre2LimitExceeded = "PCRE2: error matching: match limit exceeded";

    private readonly Regex backtracking;
    private readonly Regex? linear;
    private readonly SimulatedPattern? simulated;
    private readonly IReadOnlyDictionary<string, int>? groupNumbers;
    private readonly BackReferenceText? backReferences;
    private readonly bool isPcre2;
    private volatile bool usesLinearOnly;

    /// <summary>Compiles an expression.</summary>
    /// <param name="expression">The .NET expression.</param>
    /// <param name="options">Its options.</param>
    /// <param name="settings">Whether it was written for <c>-P</c>, whose captures and limits are a backtracking engine's, and the time limits.</param>
    /// <param name="groupNumbers">The numbers of the named groups, when the expression does not name them itself.</param>
    /// <param name="backReferences">What the text is prepared with for backreferences that ignore case; null when it needs nothing.</param>
    public CompiledPattern(
        string expression, RegexOptions options, MatcherOptions settings, IReadOnlyDictionary<string, int>? groupNumbers = null, BackReferenceText? backReferences = null)
    {
        this.backReferences = backReferences;
        this.groupNumbers = groupNumbers;
        isPcre2 = settings.Pcre2;
        simulated = isPcre2 ? null : SimulatedPattern.ReadIfNeeded(expression, options, settings.BacktrackingLimit);
        linear = isPcre2 || simulated is not null ? null : CompileLinear(expression, options);
        backtracking = new Regex(expression, options, linear is null ? settings.BacktrackingLimit : settings.LinearFallbackLimit);
    }

    /// <summary>Whether anything in <paramref name="text"/> matches.</summary>
    /// <param name="text">The text.</param>
    /// <exception cref="PatternSearchException">The search took too long, or .NET failed.</exception>
    public bool IsMatch(string text)
    {
        try
        {
            return linear?.IsMatch(text) ?? FindInContext(text, 0) is not null;
        }
        catch (Exception defect) when (defect is not PatternSearchException)
        {
            throw Failed(defect);
        }
    }

    /// <summary>The leftmost match at or after <paramref name="start"/>, or null; what is before it is seen by <c>^</c> and <c>\b</c>.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternSearchException">The search took too long, or .NET failed.</exception>
    public CapturedMatch? FindInContext(string text, int start) =>
        simulated is null ? Search(text, (regex, searched) => regex.Match(searched, start)) : simulated.Find(text, 0, start);

    /// <summary>The leftmost match at or after <paramref name="start"/>, as if the text began there; null when there is none.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where the search starts.</param>
    /// <exception cref="PatternSearchException">The search took too long, or .NET failed.</exception>
    public CapturedMatch? FindInRest(string text, int start) =>
        simulated is null ? Search(text, (regex, searched) => regex.Match(searched, start, text.Length - start)) : simulated.Find(text, start, start);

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

    private RegexMatch? Search(string text, Func<Regex, string, Match> find)
    {
        string searched = backReferences?.Unify(text) ?? text;
        Match match;
        try
        {
            match = usesLinearOnly ? find(linear!, searched) : SearchWithLimit(searched, find);
        }
        catch (Exception defect) when (defect is not PatternSearchException)
        {
            throw Failed(defect);
        }

        if (match.Index + match.Length > text.Length)
        {
            throw Failed(null);
        }

        return match.Success ? new RegexMatch(match, groupNumbers) : null;
    }

    private Match SearchWithLimit(string searched, Func<Regex, string, Match> find)
    {
        try
        {
            return find(backtracking, searched);
        }
        catch (RegexMatchTimeoutException timeout) when (linear is null)
        {
            throw GaveUp(timeout);
        }
        catch (RegexMatchTimeoutException)
        {
            usesLinearOnly = true;
            return find(linear!, searched);
        }
    }

    /// <summary>
    /// .NET 10 loses count of its captures in some repetitions of what can match no text: it runs out of memory, or gives a match that ends
    /// after the text. .NET 11 does neither. Those repetitions are simulated or, with <c>-P</c>, refused, and no other pattern is known that comes to this.
    /// </summary>
    private static PatternSearchException Failed(Exception? defect) =>
        new("snip search cannot match this pattern: .NET's regular expressions failed on the text", defect);

    private PatternSearchException GaveUp(RegexMatchTimeoutException timeout) => new(
        isPcre2
            ? Pcre2LimitExceeded
            : string.Create(CultureInfo.InvariantCulture, $"the pattern needs backtracking, and one search with it took longer than {timeout.MatchTimeout.TotalSeconds} seconds"),
        timeout);
}
