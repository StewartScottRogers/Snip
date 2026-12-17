namespace Snip.Eza.Render.Names;

/// <summary>Quotes a name as eza does unless <c>--no-quotes</c> is given.</summary>
/// <remarks>
/// Measured on eza 0.23.5: a name with a space is wrapped in single quotes (<c>'has space.txt'</c>); a name with a single
/// quote is wrapped in double quotes, with or without a space (<c>"it's.txt"</c>, <c>"q'x y"</c>); no other character
/// (<c>!$&amp;()+,;=@[^`{~#%</c>) quotes a name. An absolute path from <c>--absolute</c> is quoted as a whole.
/// </remarks>
public static class NameQuoting
{
    /// <summary>Returns the name as eza prints it.</summary>
    /// <param name="name">The name or path.</param>
    /// <param name="quote">Whether quoting is on (<see langword="false"/> under <c>--no-quotes</c>).</param>
    /// <returns>The name, quoted when it needs it.</returns>
    public static string Apply(string name, bool quote)
    {
        ArgumentNullException.ThrowIfNull(name);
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
