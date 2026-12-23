using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Bat.ColourSchemes;

/// <summary>Which characters of typed input can be put back into a Windows console.</summary>
internal static class WindowsTypedKeys
{
    private static readonly Regex KeySequence = new(@"\x1b(?:\[[0-9;?]*[ -/]*[@-~]|O[ -~])", RegexOptions.CultureInvariant);

    /// <summary>Gives the characters to type again. Cursor and function keys are left out: they were read as VT sequences, which
    /// a program that reads keys, such as a shell, would take for Escape and letters.</summary>
    /// <param name="typed">What the user typed, as UTF-8 and VT key sequences.</param>
    /// <returns>The characters.</returns>
    public static string Characters(byte[] typed) => KeySequence.Replace(Encoding.UTF8.GetString(typed), string.Empty);
}
