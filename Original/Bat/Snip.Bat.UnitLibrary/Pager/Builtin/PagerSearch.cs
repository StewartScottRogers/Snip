using System.Text.RegularExpressions;

namespace Snip.Bat.Pager.Builtin;

/// <summary>A confirmed search: its term, its direction and the rows that match, translated from minus's <c>search</c> module.</summary>
internal sealed class PagerSearch
{
    private readonly List<int> matches = [];

    /// <summary>Gets the term, or <see langword="null"/> before the first search.</summary>
    public Regex? Term { get; private set; }

    /// <summary>Gets or sets a value indicating whether the last search was started with <c>?</c>.</summary>
    public bool IsBackwards { get; set; }

    /// <summary>Gets the index of the match gone to.</summary>
    public int Mark { get; private set; }

    /// <summary>Gets the number of rows that match.</summary>
    public int Count => matches.Count;

    /// <summary>Compiles a search, without backtracking, so that no term can hang the pager.</summary>
    /// <param name="term">The regular expression.</param>
    /// <returns>The search, or <see langword="null"/> when it is not one.</returns>
    public static Regex? Compile(string term)
    {
        try
        {
            return new Regex(term, RegexOptions.NonBacktracking | RegexOptions.CultureInvariant);
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Searches for another term.</summary>
    /// <param name="term">The term.</param>
    /// <param name="rows">Every row.</param>
    /// <param name="upper">The top row shown.</param>
    /// <returns>The row of the first match at or below the top row, else of the first match, or <see langword="null"/> without one.</returns>
    public int? Start(Regex term, IReadOnlyList<PagerRow> rows, int upper)
    {
        Term = term;
        Update(rows, 0);
        Mark = Math.Max(matches.FindIndex(row => row >= upper), 0);
        return matches.Count == 0 ? null : matches[Mark];
    }

    /// <summary>Looks again at the rows that changed.</summary>
    /// <param name="rows">Every row.</param>
    /// <param name="firstChanged">The first that changed.</param>
    public void Update(IReadOnlyList<PagerRow> rows, int firstChanged)
    {
        if (Term is null)
        {
            return;
        }

        matches.RemoveAll(row => row >= firstChanged);
        for (int row = firstChanged; row < rows.Count; row++)
        {
            if (Term.IsMatch(PagerText.Visible(rows[row].Text)))
            {
                matches.Add(row);
            }
        }

        Mark = Math.Min(Mark, Math.Max(matches.Count - 1, 0));
    }

    /// <summary>Goes a number of matches down, from the first below the top row, wrapping round to the first.</summary>
    /// <param name="upper">The top row shown.</param>
    /// <param name="count">How many matches.</param>
    /// <returns>The row to show at the top, or <see langword="null"/> to stay.</returns>
    public int? Down(int upper, int count)
    {
        if (matches.Count == 0)
        {
            return null;
        }

        int first = Math.Max(matches.FindIndex(row => row > upper), 0);
        Mark = (int)((first + Math.Max(count - 1L, 0)) % matches.Count);
        return matches[Mark];
    }

    /// <summary>Goes a number of matches up from the one gone to, without wrapping.</summary>
    /// <param name="upper">The top row shown.</param>
    /// <param name="count">How many matches.</param>
    /// <returns>The row to show at the top, or <see langword="null"/> to stay.</returns>
    public int? Up(int upper, int count)
    {
        if (matches.Count == 0)
        {
            return null;
        }

        Mark = Math.Max(Mark - count, 0);
        return matches[Mark] < upper ? matches[Mark] : null;
    }
}
