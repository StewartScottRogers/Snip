using System.Text;

namespace Snip.Fzf.Terminal.Screen;

/// <summary>
/// What <see cref="AnsiSequenceDecoder"/> hands on as it reads terminal output: characters to show,
/// C0 controls to carry out, and whole escape and control sequences.
/// </summary>
internal interface IAnsiSequenceReceiver
{
    /// <summary>Shows one character; malformed UTF-8 arrives as <see cref="Rune.ReplacementChar"/>.</summary>
    /// <param name="rune">The character.</param>
    void Print(Rune rune);

    /// <summary>Carries out a C0 control byte (0x00 to 0x1F, except ESC, CAN and SUB).</summary>
    /// <param name="control">The control byte.</param>
    void Execute(byte control);

    /// <summary>An <c>ESC</c> sequence other than CSI and the control strings: <c>ESC 7</c>, <c>ESC ( B</c>.</summary>
    /// <param name="intermediates">The bytes 0x20 to 0x2F between <c>ESC</c> and the final byte.</param>
    /// <param name="final">The final byte, 0x30 to 0x7E.</param>
    void EscapeSequence(string intermediates, char final);

    /// <summary>A well-formed control sequence (<c>ESC [</c> ... final byte).</summary>
    /// <param name="sequence">The sequence.</param>
    void ControlSequence(ControlSequence sequence);
}
