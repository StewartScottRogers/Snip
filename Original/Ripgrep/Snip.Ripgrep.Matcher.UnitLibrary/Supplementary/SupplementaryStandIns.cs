using System.Text;
using System.Text.RegularExpressions;
using Snip.DotNetRegex;

namespace Snip.Ripgrep.Matcher.Supplementary;

/// <summary>
/// Makes .NET, to which a character past U+FFFF is two, match it as one: in the expression and in the text one surrogate stands for each such character
/// (ADR-0431). Neither grows by it, so .NET takes no more time or memory than for other text.
/// </summary>
internal sealed class SupplementaryStandIns
{
    /// <summary>The most characters the expression may take.</summary>
    private const int LongestExpression = 4_000_000;

    private static readonly (string Text, bool IgnoresCase) WordKey = ("\\w", false);

    private readonly CharacterKinds kinds;

    private SupplementaryStandIns(CharacterKinds kinds, string expression, string? word)
    {
        this.kinds = kinds;
        Word = word;
        Expression = expression;
    }

    /// <summary>The expression for .NET, for text that <see cref="PutInto"/> gives.</summary>
    public string Expression { get; }

    /// <summary>What <c>\w</c> is in the expression; null when it was not asked for.</summary>
    public string? Word { get; }

    /// <summary>Reads an expression.</summary>
    /// <param name="expression">An expression in which each character past U+FFFF is written whole, as <c>\U0001F600</c>.</param>
    /// <param name="options">Its options.</param>
    /// <param name="tellsWords">Whether <see cref="Word"/> is wanted, so that a boundary can be told between stand-ins.</param>
    /// <returns>
    /// The stand-ins; null when .NET finds the same without them, and when the expression tells more characters apart than there are surrogates or
    /// would become too long.
    /// </returns>
    public static SupplementaryStandIns? For(string expression, RegexOptions options, bool tellsWords = false)
    {
        List<PatternToken> tokens = [.. PatternAtomReader.ReadTokens(expression, options)];
        if (!tellsWords && tokens.TrueForAll(WrittenAtom.IsBasic))
        {
            return null;
        }

        Dictionary<(string Text, bool IgnoresCase), WrittenAtom?> atoms = ReadAtoms(tokens, tellsWords);
        CharacterKinds? kinds = CharacterKinds.Of([.. atoms.Values.OfType<WrittenAtom>().Select(atom => atom.Characters).Distinct()]);
        return kinds is null ? null : For(tokens, atoms, kinds, tellsWords);
    }

    /// <summary>Puts one surrogate into a text for each character past U+FFFF.</summary>
    /// <param name="text">The text.</param>
    public TextWithStandIns PutInto(string text)
    {
        StringBuilder written = new(text.Length);
        List<int> places = [];
        int index = 0;
        while (index < text.Length)
        {
            int length = text.AsSpan(index).IndexOfAnyInRange('\uD800', '\uDFFF');
            length = length < 0 ? text.Length - index : length;
            written.Append(text, index, length);
            index += length;
            if (Rune.TryGetRuneAt(text, Math.Min(index, text.Length - 1), out Rune character) && !character.IsBmp)
            {
                places.Add(index);
                written.Append(kinds.StandInFor(character.Value));
                index += 2;
            }
            else if (index < text.Length)
            {
                // Half a character alone, which no text read from bytes holds.
                written.Append('\uFFFD');
                index++;
            }
        }

        return new TextWithStandIns(written.ToString(), places);
    }

    private static Dictionary<(string Text, bool IgnoresCase), WrittenAtom?> ReadAtoms(IEnumerable<PatternToken> tokens, bool tellsWords) => tokens
        .Where(IsPart)
        .Select(KeyOf)
        .Concat(tellsWords ? [WordKey] : [])
        .Distinct()
        .ToDictionary(key => key, key => WrittenAtom.Read(key.Text, key.IgnoresCase));

    /// <summary>Whether a piece matches something by itself. What does not, such as a comment, can be written as what does.</summary>
    private static bool IsPart(PatternToken token) => token.Atom is { IsAnchor: false };

    private static (string Text, bool IgnoresCase) KeyOf(PatternToken token) => (token.Text, token.Options.HasFlag(RegexOptions.IgnoreCase));

    private static SupplementaryStandIns? For(List<PatternToken> tokens, Dictionary<(string Text, bool IgnoresCase), WrittenAtom?> atoms, CharacterKinds kinds, bool tellsWords)
    {
        Dictionary<(string Text, bool IgnoresCase), string> written = atoms.ToDictionary(
            atom => atom.Key, atom => Write(atom.Value, kinds) ?? atom.Key.Text);
        StringBuilder output = new();
        foreach (PatternToken token in tokens)
        {
            output.Append(IsPart(token) ? written[KeyOf(token)] : token.Text);
            if (output.Length > LongestExpression)
            {
                return null;
            }
        }

        return new SupplementaryStandIns(kinds, output.ToString(), tellsWords ? written[WordKey] : null);
    }

    /// <summary>Writes a part; null when it stays as it is.</summary>
    private static string? Write(WrittenAtom? atom, CharacterKinds kinds)
    {
        if (atom is null)
        {
            return null;
        }

        (string inside, string outside) = kinds.Write(atom.Characters);
        return atom.Write(inside, outside);
    }
}
