using System.Globalization;
using System.Numerics;
using System.Text;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>
/// What <c>(*script_run:...)</c> asks of what it matched, as rg 16.0.0 was measured to do: the characters have a script in common by their
/// script extensions, where Han goes with Hiragana and Katakana, with Bopomofo or with Hangul, and all decimal digits are of one set of ten.
/// PCRE2's source was not read: the states below were found by trying which texts rg takes, and are not all what its documentation suggests,
/// such as that Han, then Hangul, then Hiragana is a run.
/// </summary>
internal static class Pcre2ScriptRun
{
    private static readonly Lazy<Table> Scripts = new(() => new Table());

    /// <summary>Whether a text is a script run. A text of one character or none is one.</summary>
    /// <param name="text">The text.</param>
    public static bool Holds(ReadOnlySpan<char> text)
    {
        if (Rune.DecodeFromUtf16(text, out _, out int first) != System.Buffers.OperationStatus.Done || first == text.Length)
        {
            return true;
        }

        Table table = Scripts.Value;
        Run run = new();
        foreach (Rune character in text.EnumerateRunes())
        {
            if (!run.Add(table, character.Value))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The writing systems that are made of several scripts.</summary>
    [Flags]
    private enum Writing
    {
        None = 0,
        Han = 1,
        Hiragana = 2,
        Katakana = 4,
        Bopomofo = 8,
        Hangul = 16,
    }

    /// <summary>What has been seen so far.</summary>
    private enum State
    {
        /// <summary>Only characters that go with every script.</summary>
        Any,

        /// <summary>Scripts that have to have one in common with the next character.</summary>
        Common,

        /// <summary>Han, and nothing yet that settles what it is written with.</summary>
        Han,

        /// <summary>Japanese.</summary>
        Japanese,

        /// <summary>Han with Bopomofo.</summary>
        Bopomofo,

        /// <summary>Korean.</summary>
        Korean,
    }

    /// <summary>What a character is to a script run.</summary>
    /// <param name="Low">Its script extensions, one bit for each script.</param>
    /// <param name="High">The bits of the scripts past the first 128.</param>
    /// <param name="Extended">Those of its script extensions that writing systems are made of.</param>
    /// <param name="Own">Its own script, when writing systems are made of it.</param>
    /// <param name="IsUnknown">Whether it has no script.</param>
    private readonly record struct Character(UInt128 Low, ulong High, Writing Extended, Writing Own, bool IsUnknown);

    private struct Run()
    {
        private State state;
        private UInt128 low;
        private ulong high;
        private int digitZero = -1;

        public bool Add(Table table, int codePoint)
        {
            if (!AddDigit(codePoint))
            {
                return false;
            }

            Character character = table.Find(codePoint);

            // Common and Inherited characters that list no scripts go with every one.
            return !character.IsUnknown && ((character.Low == 0 && character.High == 0) || AddScripts(character));
        }

        private bool AddDigit(int codePoint)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(codePoint) != UnicodeCategory.DecimalDigitNumber)
            {
                return true;
            }

            int zero = codePoint - CharUnicodeInfo.GetDecimalDigitValue(char.ConvertFromUtf32(codePoint), 0);
            bool isSameSet = digitZero < 0 || digitZero == zero;
            digitZero = zero;
            return isSameSet;
        }

        private bool AddScripts(Character character) => state switch
        {
            State.Any => Start(character),
            State.Common => Narrow(character),
            State.Han => FollowHan(character),
            State.Japanese => Has(character, Writing.Han | Writing.Hiragana | Writing.Katakana),
            State.Bopomofo => Has(character, Writing.Han | Writing.Bopomofo),
            _ => Has(character, Writing.Han | Writing.Hangul),
        };

        private static bool Has(Character character, Writing wanted) => (character.Extended & wanted) != 0;

        private bool Start(Character character)
        {
            (low, high) = (character.Low, character.High);
            state = StateOf(character.Own);
            return true;
        }

        private bool Narrow(Character character)
        {
            low &= character.Low;
            high &= character.High;
            state = StateOf(character.Own);
            return low != 0 || high != 0;
        }

        private bool FollowHan(Character character)
        {
            Writing with = character.Extended & ~Writing.Han;
            if (with == Writing.Bopomofo)
            {
                state = State.Bopomofo;
            }
            else if (with == (Writing.Hiragana | Writing.Katakana))
            {
                state = State.Japanese;
            }

            return with != Writing.None || character.Own == Writing.Han;
        }

        private static State StateOf(Writing own) => own switch
        {
            Writing.Han => State.Han,
            Writing.Hiragana or Writing.Katakana => State.Japanese,
            Writing.Bopomofo => State.Bopomofo,
            Writing.Hangul => State.Korean,
            _ => State.Common,
        };
    }

    /// <summary>What every character is, by the ranges in which they are the same.</summary>
    private sealed class Table
    {
        private static readonly (Writing Writing, string Name)[] Systems =
        [
            (Writing.Han, "hani"),
            (Writing.Hiragana, "hira"),
            (Writing.Katakana, "kana"),
            (Writing.Bopomofo, "bopo"),
            (Writing.Hangul, "hang"),
        ];

        private readonly int[] starts;
        private readonly Character[] characters;

        public Table()
        {
            (UnicodePropertyKind Kind, string Names, int Start, int Count)[] sets =
                [.. UnicodePropertyData.Sets.Where(set => set.Kind == UnicodePropertyKind.ScriptExtensions)];

            // Where a script starts or ends: its number, or past all numbers for the own script of a writing system.
            SortedDictionary<int, List<int>> toggles = new() { [0] = [] };
            for (int script = 0; script < sets.Length; script++)
            {
                Toggle(toggles, script, sets[script]);
            }

            for (int system = 0; system < Systems.Length; system++)
            {
                string name = Systems[system].Name;
                Toggle(toggles, sets.Length + system, UnicodePropertyData.Sets.First(set => set.Kind == UnicodePropertyKind.Script && set.Names.StartsWith(name, StringComparison.Ordinal)));
            }

            starts = [.. toggles.Keys];
            characters = [.. CharactersAt(toggles.Values, sets)];
        }

        public Character Find(int codePoint)
        {
            int found = Array.BinarySearch(starts, codePoint);
            return characters[found >= 0 ? found : ~found - 1];
        }

        private static void Toggle(SortedDictionary<int, List<int>> toggles, int number, (UnicodePropertyKind Kind, string Names, int Start, int Count) set)
        {
            ReadOnlySpan<int> bounds = UnicodePropertyData.Bounds.Slice(set.Start, set.Count);
            for (int index = 0; index < bounds.Length; index++)
            {
                // A first code point starts the set, and the one after a last ends it.
                int at = bounds[index] + (index % 2);
                toggles.TryAdd(at, []);
                toggles[at].Add(number);
            }
        }

        private static IEnumerable<Character> CharactersAt(
            IEnumerable<List<int>> toggles, (UnicodePropertyKind Kind, string Names, int Start, int Count)[] sets)
        {
            int Named(string name) => Array.FindIndex(sets, set => set.Names.StartsWith(name, StringComparison.Ordinal));
            int unknown = Named("zzzz");
            int[] extended = [.. Systems.Select(system => Named(system.Name))];
            HashSet<int> on = [];
            foreach (List<int> changed in toggles)
            {
                changed.ForEach(number => _ = on.Remove(number) || on.Add(number));
                BigInteger bits = BitsOf(on.Where(number => number < sets.Length));
                yield return new Character(
                    (UInt128)(bits & UInt128.MaxValue),
                    (ulong)(bits >> 128),
                    WritingOf(system => on.Contains(extended[system])),
                    WritingOf(system => on.Contains(sets.Length + system)),
                    on.Contains(unknown));
            }
        }

        private static BigInteger BitsOf(IEnumerable<int> scripts) => scripts.Aggregate(BigInteger.Zero, (mask, bit) => mask | (BigInteger.One << bit));

        private static Writing WritingOf(Func<int, bool> isOn) =>
            Enumerable.Range(0, Systems.Length).Where(isOn).Aggregate(Writing.None, (all, system) => all | Systems[system].Writing);
    }
}
