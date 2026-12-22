using Snip.Fzf.Terminal.Platform.Windows;

namespace Snip.Fzf.Terminal.UnitTests.Platform.Windows;

/// <summary>The Alt, NUL, and Ctrl and 2 records are those Windows 11 gave for an emoji and a NUL byte sent through a pseudo-console (2026-12-21).</summary>
[TestClass]
public sealed class ConsoleKeyRecordTests
{
    [TestMethod]
    [DataRow(true, 0x41, 'a', false, true, DisplayName = "A key going down")]
    [DataRow(false, 0x41, 'a', false, false, DisplayName = "A key going up")]
    [DataRow(true, 0, '\u001b', false, true, DisplayName = "A character without a key")]
    [DataRow(false, 0x12, '\ud83d', false, true, DisplayName = "Alt going up with a character")]
    [DataRow(false, 0x12, '\0', false, false, DisplayName = "Alt going up alone")]
    [DataRow(true, 0x10, '\0', false, false, DisplayName = "Shift")]
    [DataRow(true, 0x11, '\0', true, false, DisplayName = "Ctrl")]
    [DataRow(true, 0, '\0', false, true, DisplayName = "A NUL without a key")]
    [DataRow(true, 0x32, '\0', true, true, DisplayName = "Ctrl and 2")]
    [DataRow(true, 0x20, '\0', true, true, DisplayName = "Ctrl and space")]
    [DataRow(true, 0x20, '\0', false, false, DisplayName = "Space with no character")]
    [DataRow(false, 0x32, '\0', true, false, DisplayName = "Ctrl and 2 going up")]
    public void TypesCharacter_IsTrueForWhatTheTerminalSent(bool isDown, int virtualKey, char character, bool isControlHeld, bool expected) =>
        Assert.AreEqual(expected, new ConsoleKeyRecord(isDown, 1, virtualKey, character, isControlHeld).TypesCharacter);
}
