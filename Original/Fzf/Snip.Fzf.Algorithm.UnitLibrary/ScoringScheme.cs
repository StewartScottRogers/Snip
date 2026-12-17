namespace Snip.Fzf.Algorithm;

/// <summary>
/// One of fzf 0.76.0's scoring schemes (<c>--scheme=default|path|history</c>): the bonuses a match earns at word
/// boundaries, the delimiter characters and the class assumed before the first character.
/// </summary>
public sealed class ScoringScheme
{
    /// <summary>The score of one matched character.</summary>
    public const int ScoreMatch = 16;

    /// <summary>The penalty for the first character of a gap.</summary>
    public const int ScoreGapStart = -3;

    /// <summary>The penalty for each further character of a gap.</summary>
    public const int ScoreGapExtension = -1;

    /// <summary>The bonus for a match right after a non-word character.</summary>
    public const int BonusBoundary = ScoreMatch / 2;

    /// <summary>The bonus for matching a non-word character.</summary>
    public const int BonusNonWord = ScoreMatch / 2;

    /// <summary>The bonus for a camel-case or letter-to-number transition.</summary>
    public const int BonusCamel123 = BonusBoundary + ScoreGapExtension;

    /// <summary>The least bonus a character in a consecutive run earns.</summary>
    public const int BonusConsecutive = -(ScoreGapStart + ScoreGapExtension);

    /// <summary>The multiplier of the first query character's bonus.</summary>
    public const int BonusFirstCharMultiplier = 2;

    private const string DefaultDelimiters = "/,:;|";

    private readonly string delimiters;
    private readonly CharClass[] asciiClasses = new CharClass[0x80];
    private readonly int[,] bonusMatrix = new int[(int)CharClass.Number + 1, (int)CharClass.Number + 1];

    private ScoringScheme(string name, int bonusBoundaryWhite, int bonusBoundaryDelimiter, string delimiters, CharClass initialCharClass)
    {
        this.Name = name;
        this.BonusBoundaryWhite = bonusBoundaryWhite;
        this.BonusBoundaryDelimiter = bonusBoundaryDelimiter;
        this.delimiters = delimiters;
        this.InitialCharClass = initialCharClass;
        for (int rune = 0; rune < this.asciiClasses.Length; rune++)
        {
            this.asciiClasses[rune] = this.ClassOfAscii((char)rune);
        }

        for (int previous = 0; previous <= (int)CharClass.Number; previous++)
        {
            for (int current = 0; current <= (int)CharClass.Number; current++)
            {
                this.bonusMatrix[previous, current] = this.BonusFor((CharClass)previous, (CharClass)current);
            }
        }
    }

    /// <summary>Gets the scheme's name as <c>--scheme</c> takes it.</summary>
    public string Name { get; }

    /// <summary>Gets the bonus for a match right after white space (and at the start of the text).</summary>
    public int BonusBoundaryWhite { get; }

    /// <summary>Gets the bonus for a match right after a delimiter.</summary>
    public int BonusBoundaryDelimiter { get; }

    /// <summary>Gets the class assumed before the first character of the text.</summary>
    internal CharClass InitialCharClass { get; }

    /// <summary>Returns the scheme <c>--scheme</c> names, with this platform's path separator, or <see langword="null"/> for a name fzf rejects.</summary>
    /// <param name="name">default, path or history.</param>
    /// <returns>The scheme, or <see langword="null"/>.</returns>
    public static ScoringScheme? FromName(string name) => FromName(name, Path.DirectorySeparatorChar);

    /// <summary>Returns the scheme <c>--scheme</c> names, with the path separator given, or <see langword="null"/> for a name fzf rejects.</summary>
    /// <param name="name">default, path or history.</param>
    /// <param name="pathSeparator">The platform's path separator: the path scheme's delimiters are it and <c>/</c>.</param>
    /// <returns>The scheme, or <see langword="null"/>.</returns>
    internal static ScoringScheme? FromName(string name, char pathSeparator) => name switch
    {
        "default" => new ScoringScheme(name, BonusBoundary + 2, BonusBoundary + 1, DefaultDelimiters, CharClass.White),
        "path" => new ScoringScheme(name, BonusBoundary, BonusBoundary + 1, pathSeparator == '/' ? "/" : string.Concat(pathSeparator, '/'), CharClass.Delimiter),
        "history" => new ScoringScheme(name, BonusBoundary, BonusBoundary, DefaultDelimiters, CharClass.White),
        _ => null,
    };

    /// <summary>Returns the class of a rune: from the scheme's ASCII table, or from its Unicode category above ASCII.</summary>
    /// <param name="rune">A Unicode scalar value.</param>
    /// <returns>The rune's class.</returns>
    internal CharClass ClassOf(int rune) => rune <= 0x7F ? this.asciiClasses[rune] : ClassOfNonAscii(rune);

    /// <summary>Returns the bonus for a character of class <paramref name="current"/> after one of class <paramref name="previous"/>.</summary>
    /// <param name="previous">The class of the character before.</param>
    /// <param name="current">The class of the character.</param>
    /// <returns>The bonus.</returns>
    internal int Bonus(CharClass previous, CharClass current) => this.bonusMatrix[(int)previous, (int)current];

    /// <summary>Returns the bonus of the character at <paramref name="index"/> in the unfolded text (fzf's <c>bonusAt</c>).</summary>
    /// <param name="text">The text's runes.</param>
    /// <param name="index">The character's index.</param>
    /// <returns>The bonus.</returns>
    internal int BonusAt(int[] text, int index) =>
        index == 0 ? this.BonusBoundaryWhite : this.Bonus(this.ClassOf(text[index - 1]), this.ClassOf(text[index]));

    // fzf's delimiters are all ASCII, so a rune above ASCII is never a delimiter.
    private static CharClass ClassOfNonAscii(int value)
    {
        System.Text.Rune rune = new(value);
        if (System.Text.Rune.IsLower(rune))
        {
            return CharClass.Lower;
        }

        if (System.Text.Rune.IsUpper(rune))
        {
            return CharClass.Upper;
        }

        if (System.Text.Rune.IsNumber(rune))
        {
            return CharClass.Number;
        }

        if (System.Text.Rune.IsLetter(rune))
        {
            return CharClass.Letter;
        }

        return GoUnicode.IsSpace(value) ? CharClass.White : CharClass.NonWord;
    }

    private CharClass ClassOfAscii(char rune)
    {
        if (char.IsAsciiLetterLower(rune))
        {
            return CharClass.Lower;
        }

        if (char.IsAsciiLetterUpper(rune))
        {
            return CharClass.Upper;
        }

        if (char.IsAsciiDigit(rune))
        {
            return CharClass.Number;
        }

        if (GoUnicode.IsSpace(rune))
        {
            return CharClass.White;
        }

        return this.delimiters.Contains(rune, StringComparison.Ordinal) ? CharClass.Delimiter : CharClass.NonWord;
    }

    private int BonusFor(CharClass previous, CharClass current)
    {
        if (current >= CharClass.NonWord)
        {
            switch (previous)
            {
                case CharClass.White:
                    return this.BonusBoundaryWhite;
                case CharClass.Delimiter:
                    return this.BonusBoundaryDelimiter;
                case CharClass.NonWord:
                    return BonusBoundary;
            }
        }

        return this.BonusWithinWord(previous, current);
    }

    private int BonusWithinWord(CharClass previous, CharClass current)
    {
        if ((previous == CharClass.Lower && current == CharClass.Upper) || (previous != CharClass.Number && current == CharClass.Number))
        {
            return BonusCamel123;
        }

        return current switch
        {
            CharClass.NonWord or CharClass.Delimiter => BonusNonWord,
            CharClass.White => this.BonusBoundaryWhite,
            _ => 0,
        };
    }
}
