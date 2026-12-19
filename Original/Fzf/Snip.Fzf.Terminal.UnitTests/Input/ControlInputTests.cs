using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Terminal.UnitTests.Input.InputDecoding;

namespace Snip.Fzf.Terminal.UnitTests.Input;

/// <summary>Control characters, as measured on fzf 0.76.0 (ctrl-a to ctrl-y, ctrl-space, ctrl-\ ] ^ /, backspace, tab).</summary>
[TestClass]
public sealed class ControlInputTests
{
    [TestMethod]
    [DataRow(1, 'a')]
    [DataRow(2, 'b')]
    [DataRow(3, 'c')]
    [DataRow(4, 'd')]
    [DataRow(5, 'e')]
    [DataRow(6, 'f')]
    [DataRow(7, 'g')]
    [DataRow(10, 'j')]
    [DataRow(11, 'k')]
    [DataRow(12, 'l')]
    [DataRow(14, 'n')]
    [DataRow(15, 'o')]
    [DataRow(16, 'p')]
    [DataRow(17, 'q')]
    [DataRow(18, 'r')]
    [DataRow(19, 's')]
    [DataRow(20, 't')]
    [DataRow(21, 'u')]
    [DataRow(22, 'v')]
    [DataRow(23, 'w')]
    [DataRow(24, 'x')]
    [DataRow(25, 'y')]
    [DataRow(26, 'z')]
    public void Decode_ControlLetter_IsCtrlAndTheLetter(int code, char letter)
    {
        string input = ((char)code).ToString();

        AssertDecodes(input, Character(input, letter, FzfKeyModifiers.Ctrl));
    }

    [TestMethod]
    [DataRow(28, '\\')]
    [DataRow(29, ']')]
    [DataRow(30, '^')]
    [DataRow(31, '/')]
    public void Decode_ControlPunctuation_IsCtrlAndItsCharacter(int code, char character)
    {
        string input = ((char)code).ToString();

        AssertDecodes(input, Character(input, character, FzfKeyModifiers.Ctrl));
    }

    [TestMethod]
    public void Decode_Nul_IsCtrlSpace()
    {
        AssertDecodes("\0", Key("\0", FzfKey.Space, FzfKeyModifiers.Ctrl));
    }

    [TestMethod]
    public void Decode_CtrlH_IsCtrlBackspace()
    {
        AssertDecodes("\b", Key("\b", FzfKey.Backspace, FzfKeyModifiers.Ctrl));
    }

    [TestMethod]
    public void Decode_Delete127_IsBackspace()
    {
        AssertDecodes("\u007f", Key("\u007f", FzfKey.Backspace));
    }

    [TestMethod]
    public void Decode_CtrlI_IsTab()
    {
        AssertDecodes("\t", Key("\t", FzfKey.Tab));
    }

    [TestMethod]
    public void Decode_CarriageReturn_IsEnter()
    {
        AssertDecodes("\r", Key("\r", FzfKey.Enter));
    }
}
