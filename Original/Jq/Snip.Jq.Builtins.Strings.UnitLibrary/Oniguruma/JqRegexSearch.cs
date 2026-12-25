using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// jq-1.8.2's <c>f_match</c> search loop over a string: the first match, or with <c>g</c> every match, each search
/// starting where the last match ended and, after an empty match, one UTF-8 byte further on. That byte can be inside
/// a character, where Oniguruma finds empty matches too; snip probes those positions with the character's remaining
/// bytes standing as characters U+0080 to U+00BF (ADR-0147). With <c>n</c> an empty match does not count, and with
/// <c>l</c> the longest match from any later position wins.
/// </summary>
/// <param name="regex">The compiled pattern.</param>
/// <param name="text">The string searched.</param>
/// <param name="modifiers">The modifiers.</param>
/// <param name="cancellation">The cancellation of the run.</param>
internal sealed class JqRegexSearch(JqCompiledRegex regex, string text, JqRegexModifiers modifiers, CancellationToken cancellation)
{
    private int index;
    private int inside;

    /// <summary>Gets the matches, in order.</summary>
    /// <returns>The matches.</returns>
    public IEnumerable<JqRegexHit> Hits()
    {
        while (index <= text.Length)
        {
            JqRegexHit? hit = Next();
            if (hit is null)
            {
                yield break;
            }

            yield return hit;
            if (!modifiers.Global)
            {
                yield break;
            }

            Advance(hit);
        }
    }

    private JqRegexHit? Next()
    {
        if (inside > 0)
        {
            JqRegexHit? hit = InsideCharacter();
            if (hit is not null)
            {
                return hit;
            }

            index += CharacterLength(index);
            inside = 0;
        }

        return modifiers.Longest ? Longest() : modifiers.NotEmpty ? FirstNotEmpty() : First();
    }

    private void Advance(JqRegexHit hit)
    {
        (index, inside) = hit.Length > 0 ? (hit.Start + hit.Length, 0) : hit.Inside ? (index, inside + 1) : (hit.Start, 1);
        if (index == text.Length)
        {
            index += Math.Sign(inside);
        }
        else if (inside >= Utf8Length(index))
        {
            index += CharacterLength(index);
            inside = 0;
        }
    }

    private JqRegexHit? First()
    {
        Match match = Find(pattern => pattern.Search, text, index);
        return match.Success ? new JqRegexHit(match.Index, match.Length, match.Groups, false) : null;
    }

    private JqRegexHit? FirstNotEmpty()
    {
        for (int start = index; start <= text.Length; start += Step(start))
        {
            Match match = MatchNotEmpty(start);
            if (match.Success)
            {
                return new JqRegexHit(match.Index, match.Length, match.Groups, false);
            }
        }

        return null;
    }

    private JqRegexHit? Longest()
    {
        JqRegexHit? best = null;
        for (int start = index; start <= text.Length; start += Step(start))
        {
            int shortest = best is null ? (modifiers.NotEmpty ? 1 : 0) : best.Length + 1;
            best = IsMatchAt(start) ? LongestAt(start, shortest) ?? best : best;
        }

        return best;
    }

    private JqRegexHit? LongestAt(int start, int shortest)
    {
        for (int end = text.Length; end - start >= shortest; end -= PreviousLength(end))
        {
            Match match = MatchBetween(start, end);
            if (match.Success)
            {
                return new JqRegexHit(start, end - start, match.Groups, false);
            }
        }

        return null;
    }

    private JqRegexHit? InsideCharacter()
    {
        int units = CharacterLength(index);
        byte[] bytes = Encoding.UTF8.GetBytes(text.Substring(index, units));
        for (; inside < bytes.Length; inside++)
        {
            string probe = text[..(index + units)] + string.Concat(bytes[inside..].Select(octet => (char)octet)) + text[(index + units)..];
            Match match = MatchAt(probe, index + units);
            if (match.Success && match.Length == 0)
            {
                return new JqRegexHit(index + units, 0, match.Groups, true);
            }
        }

        return null;
    }

    private Match MatchNotEmpty(int start) => Find(pattern => pattern.AnchoredNotEmpty, text, start);

    private bool IsMatchAt(int start) => Ask(pattern => pattern.Anchored.IsMatch(text, start));

    private Match MatchBetween(int start, int end) => Find(pattern => pattern.EndingBefore(text.Length - end), text, start);

    private Match MatchAt(string probe, int start) => Find(pattern => pattern.Anchored, probe, start);

    private Match Find(Func<JqCompiledRegex, Regex> form, string searched, int start) =>
        Ask(pattern => JqMatchBounds.Check(form(pattern).Match(searched, start), start, searched.Length));

    private T Ask<T>(Func<JqCompiledRegex, T> question) => JqRegexPatience.Ask(regex, question, cancellation);

    private int Step(int start) => start < text.Length ? CharacterLength(start) : 1;

    private int CharacterLength(int at) => char.IsSurrogatePair(text, at) ? 2 : 1;

    private int PreviousLength(int end) => char.IsLowSurrogate(text[end - 1]) ? 2 : 1;

    private int Utf8Length(int at)
    {
        return text[at] switch
        {
            < '\u0080' => 1,
            < '\u0800' => 2,
            _ => char.IsSurrogatePair(text, at) ? 4 : 3,
        };
    }
}
