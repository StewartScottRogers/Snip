using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Terminal.UnitTests.Input.InputDecoding;

namespace Snip.Fzf.Terminal.UnitTests.Input;

/// <summary>Every <see cref="FzfKey"/> comes from at least one byte sequence.</summary>
[TestClass]
public sealed class KeyReachabilityTests
{
    private static readonly Dictionary<FzfKey, string> SequenceOfKey = new()
    {
        [FzfKey.Character] = "a",
        [FzfKey.Space] = " ",
        [FzfKey.Enter] = "\r",
        [FzfKey.Tab] = "\t",
        [FzfKey.Backspace] = "\u007f",
        [FzfKey.Escape] = "\e\e",
        [FzfKey.Up] = "\e[A",
        [FzfKey.Down] = "\e[B",
        [FzfKey.Left] = "\e[D",
        [FzfKey.Right] = "\e[C",
        [FzfKey.Home] = "\e[H",
        [FzfKey.End] = "\e[F",
        [FzfKey.Insert] = "\e[2~",
        [FzfKey.Delete] = "\e[3~",
        [FzfKey.PageUp] = "\e[5~",
        [FzfKey.PageDown] = "\e[6~",
        [FzfKey.F1] = "\eOP",
        [FzfKey.F2] = "\eOQ",
        [FzfKey.F3] = "\eOR",
        [FzfKey.F4] = "\eOS",
        [FzfKey.F5] = "\e[15~",
        [FzfKey.F6] = "\e[17~",
        [FzfKey.F7] = "\e[18~",
        [FzfKey.F8] = "\e[19~",
        [FzfKey.F9] = "\e[20~",
        [FzfKey.F10] = "\e[21~",
        [FzfKey.F11] = "\e[23~",
        [FzfKey.F12] = "\e[24~",
    };

    [TestMethod]
    public void Decode_EveryKey_HasASequenceThatProducesIt()
    {
        foreach (FzfKey key in Enum.GetValues<FzfKey>())
        {
            Assert.IsTrue(SequenceOfKey.TryGetValue(key, out string? sequence), $"{key} has no sequence");

            List<FzfTerminalEvent> events = DecodeAll(sequence);

            Assert.HasCount(1, events, key.ToString());
            Assert.AreEqual(key, ((FzfKeyEvent)events[0]).Key);
        }
    }
}
