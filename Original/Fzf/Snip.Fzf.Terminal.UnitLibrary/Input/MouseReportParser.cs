using System.Globalization;
using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Input;

/// <summary>
/// An SGR mouse report, <c>ESC[&lt;b;x;yM</c> for a press and <c>...m</c> for a release, translated from fzf
/// 0.76.0's <c>mouseSequence</c> (<c>src/tui/light.go</c>, MIT). The button code's low two bits are the
/// button (0 left, 1 middle, 2 right, 3 none), 4 is Shift, 8 Alt, 16 Ctrl, 32 a drag, and 64 on means
/// the wheel (64 up, 65 down). Double clicks are left to the finder's keymap, which keeps the clock.
/// </summary>
internal static class MouseReportParser
{
    private const int WheelCode = 64;

    private static readonly FzfMouseButton[] Buttons = [FzfMouseButton.Left, FzfMouseButton.Middle, FzfMouseButton.Right, FzfMouseButton.None];

    private static readonly FzfMouseButton[] WheelDirections = [FzfMouseButton.ScrollUp, FzfMouseButton.ScrollDown, FzfMouseButton.None, FzfMouseButton.None];

    /// <summary>The mouse event at the start of <paramref name="sequence"/>, which starts with <c>ESC[&lt;</c>.</summary>
    public static ParsedInput Parse(ReadOnlySpan<byte> sequence)
    {
        int frame = FrameEnd(sequence);
        return frame > 0 ? ParseParameters(sequence, frame) : ParsedInput.Ignored(3);
    }

    /// <summary>The length of a report ended by <c>M</c> or <c>m</c>, or 0 when the sequence is not one (fzf wants at least nine bytes).</summary>
    private static int FrameEnd(ReadOnlySpan<byte> sequence)
    {
        int frame = sequence.Length < 9 ? 0 : InputFraming.CsiEnd(sequence);
        return frame > 0 && (sequence[frame - 1] is (byte)'M' or (byte)'m') ? frame : 0;
    }

    private static ParsedInput ParseParameters(ReadOnlySpan<byte> sequence, int frame)
    {
        string[] parameters = Encoding.ASCII.GetString(sequence[3..(frame - 1)]).Split(';', 3);
        if (parameters.Length != 3)
        {
            return ParsedInput.Ignored(3);
        }

        int code = ToInteger(parameters[0]);
        int column = ToInteger(parameters[1]) - 1;
        int row = ToInteger(parameters[2]) - 1;
        if (code < 0 || column < 0)
        {
            return ParsedInput.Ignored(3);
        }

        bool isPressed = sequence[frame - 1] == (byte)'M';
        return row < 0 ? ParsedInput.Ignored(frame) : ParsedInput.OfEvent(frame, ToEvent(code, row, column, isPressed));
    }

    private static FzfMouseEvent ToEvent(int code, int row, int column, bool isPressed)
    {
        FzfMouseButton button = code >= WheelCode ? WheelDirections[code & 0b11] : Buttons[code & 0b11];
        return new FzfMouseEvent(row, column, button, isPressed, false, ModifiersOf(code));
    }

    private static FzfKeyModifiers ModifiersOf(int code)
    {
        FzfKeyModifiers modifiers = (code & 0b10000) != 0 ? FzfKeyModifiers.Ctrl : FzfKeyModifiers.None;
        modifiers |= (code & 0b01000) != 0 ? FzfKeyModifiers.Alt : FzfKeyModifiers.None;
        return modifiers | ((code & 0b00100) != 0 ? FzfKeyModifiers.Shift : FzfKeyModifiers.None);
    }

    /// <summary>A number as Go's <c>strconv.Atoi</c> reads it (an optional sign, then digits), or -1.</summary>
    private static int ToInteger(string text) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value) ? value : -1;
}
