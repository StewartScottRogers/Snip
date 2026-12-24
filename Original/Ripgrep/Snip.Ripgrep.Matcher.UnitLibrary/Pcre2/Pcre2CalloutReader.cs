namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>Skips callouts such as <c>(?C1)</c>, at which PCRE2 would call ripgrep if it had asked for that. They change nothing.</summary>
/// <param name="cursor">Where the pattern is read.</param>
internal sealed class Pcre2CalloutReader(Pcre2Cursor cursor)
{
    private const int GreatestNumber = 255;

    /// <summary>Skips the callout, whose <c>C</c> is next.</summary>
    public void Skip()
    {
        cursor.Index++;
        cursor.Require(!cursor.IsAtEnd, Pcre2Reasons.MissingParenthesis);
        if (char.IsAsciiDigit(cursor.Current))
        {
            SkipNumber();
        }
        else if (cursor.Current != ')')
        {
            SkipText();
        }

        cursor.Require(cursor.Take(")"), "closing parenthesis for (?C expected");
    }

    private void SkipNumber()
    {
        int number = 0;
        while (char.IsAsciiDigit(cursor.Current))
        {
            number = (number * 10) + (cursor.Pattern[cursor.Index++] - '0');
            cursor.Require(number <= GreatestNumber, "number after (?C is greater than 255");
        }
    }

    /// <summary>Skips a text between two of the same character, or in braces. Two of what ends it stand for one of them.</summary>
    private void SkipText()
    {
        int start = cursor.Index;
        cursor.Require("`'\"^%#${".Contains(cursor.Current), "unrecognized string delimiter follows (?C");
        char end = cursor.Current == '{' ? '}' : cursor.Current;
        do
        {
            cursor.Index++;
            cursor.TakeWhile(character => character != end);
            if (cursor.IsAtEnd)
            {
                cursor.Refuse(start, "missing terminating delimiter for callout with string argument");
            }

            cursor.Index++;
        }
        while (cursor.Current == end);
    }
}
