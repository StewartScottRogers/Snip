namespace Snip.Eza.Sorting;

/// <summary>
/// Compares names in natural order as eza 0.23.5 does: white space is skipped, a run of digits compares by value
/// (a run starting with zero compares digit by digit, so <c>a001</c> &lt; <c>a01</c> &lt; <c>a1</c>), and other
/// characters compare by code point, lower-cased first when case is ignored.
/// </summary>
internal sealed class NaturalNameComparer : IComparer<string>
{
    private readonly bool _ignoreCase;

    private NaturalNameComparer(bool ignoreCase) => _ignoreCase = ignoreCase;

    /// <summary>Gets the comparer that ignores case (<c>name</c>).</summary>
    public static NaturalNameComparer IgnoringCase { get; } = new(ignoreCase: true);

    /// <summary>Gets the comparer that respects case (<c>Name</c>).</summary>
    public static NaturalNameComparer CaseSensitive { get; } = new(ignoreCase: false);

    /// <inheritdoc/>
    public int Compare(string? x, string? y)
    {
        string left = x ?? string.Empty;
        string right = y ?? string.Empty;
        int leftIndex = 0;
        int rightIndex = 0;
        while (true)
        {
            leftIndex = SkipWhiteSpace(left, leftIndex);
            rightIndex = SkipWhiteSpace(right, rightIndex);
            char leftCharacter = At(left, leftIndex);
            char rightCharacter = At(right, rightIndex);
            int numbers = CompareNumbersAt(left, leftIndex, right, rightIndex);
            if (numbers != 0)
            {
                return numbers;
            }

            int characters = CompareCharacters(leftCharacter, rightCharacter);
            if (characters != 0 || leftCharacter == '\0')
            {
                return characters;
            }

            leftIndex++;
            rightIndex++;
        }
    }

    private static char At(string text, int index) => index < text.Length ? text[index] : '\0';

    private static int SkipWhiteSpace(string text, int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }

        return index;
    }

    private static int CompareNumbersAt(string left, int leftIndex, string right, int rightIndex)
    {
        char leftCharacter = At(left, leftIndex);
        char rightCharacter = At(right, rightIndex);
        if (!char.IsAsciiDigit(leftCharacter) || !char.IsAsciiDigit(rightCharacter))
        {
            return 0;
        }

        return leftCharacter == '0' || rightCharacter == '0'
            ? CompareFractional(left, leftIndex, right, rightIndex)
            : CompareWhole(left, leftIndex, right, rightIndex);
    }

    private static int CompareWhole(string left, int leftIndex, string right, int rightIndex)
    {
        int bias = 0;
        while (true)
        {
            bool leftDigit = char.IsAsciiDigit(At(left, leftIndex));
            bool rightDigit = char.IsAsciiDigit(At(right, rightIndex));
            if (leftDigit != rightDigit)
            {
                return leftDigit ? 1 : -1;
            }

            if (!leftDigit)
            {
                return Math.Sign(bias);
            }

            bias = bias != 0 ? bias : At(left, leftIndex).CompareTo(At(right, rightIndex));
            leftIndex++;
            rightIndex++;
        }
    }

    private static int CompareFractional(string left, int leftIndex, string right, int rightIndex)
    {
        while (true)
        {
            bool leftDigit = char.IsAsciiDigit(At(left, leftIndex));
            bool rightDigit = char.IsAsciiDigit(At(right, rightIndex));
            if (leftDigit != rightDigit)
            {
                return leftDigit ? 1 : -1;
            }

            if (!leftDigit)
            {
                return 0;
            }

            int difference = At(left, leftIndex).CompareTo(At(right, rightIndex));
            if (difference != 0)
            {
                return Math.Sign(difference);
            }

            leftIndex++;
            rightIndex++;
        }
    }

    private int CompareCharacters(char left, char right) =>
        _ignoreCase
            ? char.ToLowerInvariant(left).CompareTo(char.ToLowerInvariant(right))
            : left.CompareTo(right);
}
