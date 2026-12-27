namespace Snip.Eza.Render.Names;

/// <summary>Quotes a name as eza does unless <c>--no-quotes</c> is given.</summary>
/// <remarks>
/// Measured on eza 0.23.5: a name with a space is wrapped in single quotes (<c>'has space.txt'</c>); a name with a single
/// quote is wrapped in double quotes, with or without a space (<c>"it's.txt"</c>, <c>"q'x y"</c>); no other character
/// (<c>!$&amp;()+,;=@[^`{~#%"\</c>, a tab, a line feed or another control character) quotes a name. An absolute path from
/// <c>--absolute</c> is quoted as a whole.
/// </remarks>
public static class NameQuoting
{
    /// <summary>Returns the name as eza prints it without colour: quoted, its control characters written as escapes (<c>\u{1b}</c>).</summary>
    /// <param name="name">The name or path.</param>
    /// <param name="quote">Whether quoting is on (<see langword="false"/> under <c>--no-quotes</c>, which still escapes).</param>
    /// <param name="escapesC1">Whether C1 controls are escaped too, as they are for a terminal.</param>
    /// <returns>The name, quoted when it needs it, without a C0 control character or DEL, nor, when asked, a C1 control.</returns>
    public static string Apply(string name, bool quote, bool escapesC1 = false)
    {
        ArgumentNullException.ThrowIfNull(name);
        return ControlCharacters.Escape(QuoteUnescaped(name, quote), escapesC1);
    }

    /// <summary>Returns the name quoted, its control characters still as they are, for <see cref="NameCell"/> to escape and paint.</summary>
    /// <param name="name">The name or path.</param>
    /// <param name="quote">Whether quoting is on.</param>
    /// <returns>The name, quoted when it needs it; not safe to print.</returns>
    public static string QuoteUnescaped(string name, bool quote)
    {
        if (!quote)
        {
            return name;
        }

        if (name.Contains('\'', StringComparison.Ordinal))
        {
            return "\"" + name + "\"";
        }

        return name.Contains(' ', StringComparison.Ordinal) ? "'" + name + "'" : name;
    }
}
