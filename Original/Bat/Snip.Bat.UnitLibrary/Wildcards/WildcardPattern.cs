using System.Text;

namespace Snip.Bat.Wildcards;

/// <summary>A wildcard pattern for names: <c>?</c>, <c>*</c>, <c>[abc]</c>, <c>[a-z]</c>, <c>[!abc]</c>, and <c>**</c> as a whole path component.
/// Translated from <c>Pattern</c> of the crate glob 0.3.3 (src/lib.rs, MIT), as wild uses it: ASCII letters match in either case.</summary>
internal sealed class WildcardPattern
{
    private readonly List<Token> tokens = [];
    private readonly Rune[] source;

    private WildcardPattern(string text)
    {
        Text = text;
        source = [.. text.EnumerateRunes()];
    }

    private enum TokenKind
    {
        Literal,
        AnyCharacter,
        AnyOf,
        NoneOf,
        AnySequence,
    }

    /// <summary>Gets the pattern as it was given.</summary>
    public string Text { get; }

    /// <summary>Gets a value indicating whether it holds a wildcard.</summary>
    public bool HasWildcards => tokens.Exists(token => token.Kind != TokenKind.Literal);

    /// <summary>Gets a value indicating whether it holds <c>**</c>, which stands for any number of directories.</summary>
    public bool IsRecursive { get; private set; }

    /// <summary>Gets a value indicating whether a dot stands first, so that it can match <c>.</c> and <c>..</c>.</summary>
    public bool StartsWithDot => Text.StartsWith('.');

    /// <summary>Reads a pattern.</summary>
    /// <param name="text">The pattern.</param>
    /// <returns>The pattern, or <see langword="null"/> when it is not a valid one: <c>***</c>, <c>a**</c> or <c>[a</c>.</returns>
    public static WildcardPattern? Parse(string text)
    {
        WildcardPattern pattern = new(text);
        int position = 0;
        while (position < pattern.source.Length)
        {
            int length = pattern.ReadToken(position);
            if (length == 0)
            {
                return null;
            }

            position += length;
        }

        return pattern;
    }

    /// <summary>Whether a character separates the parts of a path.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a slash and a backslash.</returns>
    public static bool IsSeparator(char character) => character is '/' or '\\';

    /// <summary>Whether a whole name matches.</summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public bool Matches(string name)
    {
        Rune[] characters = [.. name.EnumerateRunes()];
        int position = 0;
        int token = 0;
        int lastSequence = -1;
        int sequenceEnd = 0;
        while (position < characters.Length)
        {
            if (IsSequenceAt(token))
            {
                lastSequence = token++;
                sequenceEnd = position;
            }
            else if (IsMatchAt(token, characters[position]))
            {
                token++;
                position++;
            }
            else if (lastSequence >= 0)
            {
                token = lastSequence + 1; // Let the last * take one character more.
                position = ++sequenceEnd;
            }
            else
            {
                return false;
            }
        }

        return tokens.Skip(token).All(rest => rest.Kind == TokenKind.AnySequence);
    }

    private bool IsSequenceAt(int token) => token < tokens.Count && tokens[token].Kind == TokenKind.AnySequence;

    private bool IsMatchAt(int token, Rune character) => token < tokens.Count && tokens[token].Matches(character);

    // Adds the token at a position and gives its length, or nothing for an invalid one.
    private int ReadToken(int position)
    {
        switch (source[position].Value)
        {
            case '*':
                return ReadStars(position);
            case '[':
                return ReadSet(position);
            case '?':
                tokens.Add(new Token(TokenKind.AnyCharacter));
                return 1;
            default:
                tokens.Add(new Token(TokenKind.Literal, source[position]));
                return 1;
        }
    }

    private int ReadStars(int start)
    {
        int end = start + source.Skip(start).TakeWhile(character => character.Value == '*').Count();

        tokens.Add(new Token(TokenKind.AnySequence));
        if (end - start == 1)
        {
            return 1;
        }

        IsRecursive = end - start == 2 && IsBorder(start - 1) && IsBorder(end);
        return IsRecursive ? 2 : 0;
    }

    // Whether a part of the path ends at a position: a separator, or either end of the pattern.
    private bool IsBorder(int position) => position < 0 || position == source.Length || source[position].Value is '/' or '\\';

    private int ReadSet(int start)
    {
        bool isNegated = start + 1 < source.Length && source[start + 1].Value == '!';
        int first = start + (isNegated ? 2 : 1);
        int end = Array.FindIndex(source, Math.Min(first + 1, source.Length), character => character.Value == ']'); // A ] in the first place belongs to the set.
        if (end < 0)
        {
            return 0;
        }

        tokens.Add(new Token(isNegated ? TokenKind.NoneOf : TokenKind.AnyOf, Ranges: Ranges(source.AsSpan(first, end - first))));
        return end - start + 1;
    }

    private static List<(Rune First, Rune Last)> Ranges(ReadOnlySpan<Rune> set)
    {
        List<(Rune First, Rune Last)> ranges = [];
        while (set.Length > 0)
        {
            int length = set.Length >= 3 && set[1].Value == '-' ? 3 : 1;
            ranges.Add((set[0], set[length - 1]));
            set = set[length..];
        }

        return ranges;
    }

    private static Rune LowerAscii(Rune character) => character.IsAscii ? Rune.ToLowerInvariant(character) : character;

    private sealed record Token(TokenKind Kind, Rune Character = default, IReadOnlyList<(Rune First, Rune Last)>? Ranges = null)
    {
        public bool Matches(Rune character) => Kind switch
        {
            TokenKind.Literal => LowerAscii(character) == LowerAscii(Character),
            TokenKind.AnyCharacter => true,
            _ => IsInRanges(character) == (Kind == TokenKind.AnyOf),
        };

        private bool IsInRanges(Rune character) => Ranges!.Any(range => IsBetween(character, range.First, range.Last) || IsInRangeOfLetters(character, range));

        // Case is passed over only where both ends are ASCII letters, or the one character there is.
        private static bool IsInRangeOfLetters(Rune character, (Rune First, Rune Last) range) =>
            IsAsciiLetter(range.First) && IsAsciiLetter(range.Last) && IsBetween(LowerAscii(character), LowerAscii(range.First), LowerAscii(range.Last));

        private static bool IsAsciiLetter(Rune character) => character.IsAscii && Rune.IsLetter(character);

        private static bool IsBetween(Rune character, Rune first, Rune last) => character >= first && character <= last;
    }
}
