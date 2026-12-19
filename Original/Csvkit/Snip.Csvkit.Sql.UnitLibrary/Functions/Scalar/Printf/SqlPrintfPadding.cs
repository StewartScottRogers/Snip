namespace Snip.Csvkit.Sql.Functions.Scalar.Printf;

/// <summary>Pads a conversion's text with spaces to its width, on the left, or on the right with the <c>-</c> flag.</summary>
internal static class SqlPrintfPadding
{
    /// <summary>The padded text.</summary>
    /// <param name="text">The conversion's text.</param>
    /// <param name="length">Its length as the width counts it: bytes or characters.</param>
    /// <param name="specification">The conversion.</param>
    internal static string Pad(string text, int length, SqlPrintfSpecification specification)
    {
        string padding = new(' ', Math.Max(specification.Width - length, 0));
        return specification.LeftAlign ? text + padding : padding + text;
    }

    /// <summary><paramref name="digits"/> with leading zeros to at least <paramref name="count"/> digits.</summary>
    internal static string ZeroFill(string digits, int count) => digits.PadLeft(Math.Max(count, digits.Length), '0');

    /// <summary>Digits with a comma between each group of three from the right.</summary>
    internal static string WithThousands(string digits)
    {
        int firstGroup = digits.Length % 3 == 0 ? 3 : digits.Length % 3;
        List<string> groups = [digits[..firstGroup]];
        for (int start = firstGroup; start < digits.Length; start += 3)
        {
            groups.Add(digits.Substring(start, 3));
        }

        return string.Join(',', groups);
    }
}
