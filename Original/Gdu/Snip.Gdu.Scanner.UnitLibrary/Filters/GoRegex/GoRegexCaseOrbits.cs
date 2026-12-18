using System.Text;

namespace Snip.Gdu.Scanner.Filters.GoRegex;

/// <summary>
/// The code points that fold together under <c>(?i)</c>, as Go's <c>unicode.SimpleFold</c> orbits do: <c>k</c>, <c>K</c> and
/// the Kelvin sign; <c>s</c>, <c>S</c> and the long s. Built once from .NET's invariant case mappings, leaving out the dotted
/// and dotless Turkish i, which have no simple fold.
/// </summary>
internal static class GoRegexCaseOrbits
{
    private static readonly Lazy<Dictionary<int, int[]>> Orbits = new(Build);

    /// <summary>Gets, for each code point that folds to another, every code point of its orbit.</summary>
    public static IReadOnlyDictionary<int, int[]> ByRune => Orbits.Value;

    private static Dictionary<int, int[]> Build()
    {
        Dictionary<int, List<int>> byKey = [];
        for (int code = 0; code <= GoRegexRuneSet.MaxRune; code++)
        {
            if (Folds(code))
            {
                AddToOrbit(byKey, new Rune(code));
            }
        }

        Dictionary<int, int[]> byRune = [];
        foreach (List<int> orbit in byKey.Values)
        {
            IndexOrbit(byRune, [.. orbit]);
        }

        return byRune;
    }

    private static void IndexOrbit(Dictionary<int, int[]> byRune, int[] orbit)
    {
        for (int index = 0; orbit.Length > 1 && index < orbit.Length; index++)
        {
            byRune[orbit[index]] = orbit;
        }
    }

    private static bool Folds(int code) => Rune.IsValid(code) && code is not (0x130 or 0x131) && HasCase(new Rune(code));

    private static bool HasCase(Rune rune) => Rune.ToUpperInvariant(rune) != rune || Rune.ToLowerInvariant(rune) != rune;

    private static void AddToOrbit(Dictionary<int, List<int>> byKey, Rune rune)
    {
        int key = Rune.ToLowerInvariant(Rune.ToUpperInvariant(rune)).Value;
        if (!byKey.TryGetValue(key, out List<int>? orbit))
        {
            orbit = [];
            byKey[key] = orbit;
        }

        orbit.Add(rune.Value);
    }
}
