using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher.Simulation;

/// <summary>
/// Tells which characters a part of an expression matches, such as <c>a</c>, <c>\w</c> or <c>[^b]</c>. .NET is asked once for each character
/// met. Any number of threads may ask at once.
/// </summary>
/// <param name="written">How the part is written.</param>
/// <param name="options">The options in force there.</param>
internal sealed class CharacterTest(string written, RegexOptions options)
{
    private const int PageSize = 256;

    private readonly Regex regex = new(written, options);

    // By a character's upper and then its lower byte. A page is made when one of its characters is first asked for.
    private readonly Answer[]?[] pages = new Answer[]?[PageSize];

    /// <summary>A byte, so that no thread reads half of one another writes.</summary>
    private enum Answer : byte
    {
        Unknown,
        Matches,
        DoesNotMatch,
    }

    /// <summary>Whether a character matches.</summary>
    /// <param name="character">The character.</param>
    public bool Matches(char character)
    {
        Answer[] page = pages[character / PageSize] ??= new Answer[PageSize];
        Answer answer = page[character % PageSize];
        if (answer == Answer.Unknown)
        {
            answer = regex.IsMatch([character]) ? Answer.Matches : Answer.DoesNotMatch;
            page[character % PageSize] = answer;
        }

        return answer == Answer.Matches;
    }
}
