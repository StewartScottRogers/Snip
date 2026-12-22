using System.Text;

namespace Snip.Bat.Paging.Content;

/// <summary>
/// Removes overstriking from a line as bat 0.27.0 does for the Manpage and Command Help syntaxes
/// (<c>strip_overstrike</c> in src/preprocessor.rs): each backspace deletes the character before it, so nroff's bold
/// <c>x\bx</c> and underlined <c>_\bx</c> become <c>x</c>.
/// </summary>
public static class OverstrikeStripper
{
    /// <summary>
    /// Strips <paramref name="line"/>.
    /// </summary>
    /// <param name="line">The decoded line.</param>
    /// <returns>The line without its backspaces and the characters they delete.</returns>
    public static string Strip(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        StringBuilder output = new(line.Length);
        foreach (Rune rune in line.EnumerateRunes())
        {
            if (rune.Value == '\b')
            {
                DeleteLastCharacter(output);
            }
            else
            {
                output.Append(rune.ToString());
            }
        }

        return output.ToString();
    }

    private static void DeleteLastCharacter(StringBuilder output)
    {
        int width = output.Length > 1 && char.IsLowSurrogate(output[^1]) ? 2 : 1;
        output.Length = Math.Max(output.Length - width, 0);
    }
}
