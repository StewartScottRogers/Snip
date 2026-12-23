using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Bat.Themes.Selection;

/// <summary>
/// The question that finds a terminal's colour scheme, and what the terminal sends back, told apart from what the user types
/// meanwhile. The question asks for the text colour (OSC 10), the background colour (OSC 11) and then the device attributes
/// (DA1), which nearly every terminal answers: terminals answer in order, so one that answers DA1 first does not know the
/// colour questions and need not be waited for. Translated from the terminal-colorsaurus crate 1.0.3 (MIT, Bat.md).
/// </summary>
public sealed class TerminalColourAnswers
{
    private const char Interrupt = '\u0003';

    private static readonly Regex ColourAnswer = new(@"\x1b\]1(?<which>[01]);(?<colour>[^\x07\x1b]*)(?:\x07|\x1b\\)", RegexOptions.CultureInvariant);
    private static readonly Regex DeviceAttributes = new(@"\x1b\[\?[0-9;]*c", RegexOptions.CultureInvariant);
    private static readonly Regex CutOffAnswer = new(@"\x1b(?:\]1[01];[^\x07\x1b]*\x1b?|\[\?[0-9;]*)\z", RegexOptions.CultureInvariant);

    // One character a byte.
    private readonly StringBuilder received = new();

    /// <summary>Gets the bytes that ask the terminal. The colour questions end with BEL, which rxvt-unicode needs.</summary>
    public static ReadOnlySpan<byte> Question => "\u001b]10;?\u0007\u001b]11;?\u0007\u001b[c"u8;

    /// <summary>Gets a value indicating whether nothing more need be waited for: the terminal has answered the last question, or the user has pressed Ctrl+C.</summary>
    public bool IsComplete
    {
        get
        {
            string text = received.ToString();
            return text.Contains(Interrupt, StringComparison.Ordinal) || DeviceAttributes.IsMatch(text);
        }
    }

    /// <summary>Gets the colour scheme, or <see langword="null"/> when the terminal has not given both colours. Equal colours are light when lighter than middle grey.</summary>
    public ColourScheme? ColourScheme
    {
        get
        {
            float? text = Lightness("0");
            float? background = Lightness("1");
            return text is null || background is null
                ? null
                : background > text || (background == text && background > 0.5f) ? Selection.ColourScheme.Light : Selection.ColourScheme.Dark;
        }
    }

    /// <summary>Adds bytes read from the terminal.</summary>
    /// <param name="bytes">The bytes.</param>
    public void Add(ReadOnlySpan<byte> bytes) => received.Append(Encoding.Latin1.GetString(bytes));

    /// <summary>Gives what the user typed: everything received that is no answer, nor the start of one cut off.</summary>
    /// <returns>The bytes, in the order they came.</returns>
    public byte[] TypedInput()
    {
        string typed = DeviceAttributes.Replace(ColourAnswer.Replace(received.ToString(), string.Empty), string.Empty);
        return Encoding.Latin1.GetBytes(CutOffAnswer.Replace(typed, string.Empty));
    }

    private float? Lightness(string which) => ColourAnswer.Matches(received.ToString())
        .Where(answer => answer.Groups["which"].Value == which)
        .Select(answer => TerminalColour.Parse(answer.Groups["colour"].Value)?.PerceivedLightness)
        .FirstOrDefault();
}
