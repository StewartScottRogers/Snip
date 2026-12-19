using System.Text;
using Snip.Fzf.Terminal.Input;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.UnitTests.Input;

/// <summary>Drives an <see cref="FzfInputDecoder"/> on a <see cref="ManualClock"/> and builds the events tests expect.</summary>
internal sealed class InputDecoding
{
    /// <summary>Long enough for every wait the decoder has to run out.</summary>
    public static readonly TimeSpan LongPause = TimeSpan.FromSeconds(1);

    public InputDecoding(TimeSpan? escapeDelay = null)
    {
        Decoder = escapeDelay is null ? new FzfInputDecoder(Clock) : new FzfInputDecoder(Clock, escapeDelay.Value);
    }

    public ManualClock Clock { get; } = new();

    public FzfInputDecoder Decoder { get; }

    /// <summary>The bytes of a test string: each character is one byte (Latin-1), so <c>"\e[A"</c> is three bytes.</summary>
    public static byte[] Bytes(string text) => Encoding.Latin1.GetBytes(text);

    /// <summary>Every event of <paramref name="reads"/>, each read one call, then what a long pause lets out.</summary>
    public static List<FzfTerminalEvent> DecodeAll(params string[] reads)
    {
        InputDecoding decoding = new();
        List<FzfTerminalEvent> events = [.. reads.SelectMany(read => decoding.Decoder.Decode(Bytes(read)))];
        decoding.Clock.Advance(LongPause);
        events.AddRange(decoding.Decoder.DecodeExpired());
        return events;
    }

    /// <summary>Asserts that <paramref name="reads"/> decode to exactly <paramref name="expected"/>.</summary>
    public static void AssertDecodes(string[] reads, params FzfTerminalEvent[] expected) =>
        CollectionAssert.AreEqual(expected, DecodeAll(reads));

    /// <summary>Asserts that one read of <paramref name="input"/> decodes to exactly <paramref name="expected"/>.</summary>
    public static void AssertDecodes(string input, params FzfTerminalEvent[] expected) =>
        AssertDecodes([input], expected);

    /// <summary>A key without a character, with the bytes it came from.</summary>
    public static FzfKeyEvent Key(string bytes, FzfKey key, FzfKeyModifiers modifiers = FzfKeyModifiers.None) =>
        new(key, modifiers, null, Bytes(bytes));

    /// <summary>A character key, with the bytes it came from.</summary>
    public static FzfKeyEvent Character(string bytes, char character, FzfKeyModifiers modifiers = FzfKeyModifiers.None) =>
        new(FzfKey.Character, modifiers, new Rune(character), Bytes(bytes));

    /// <summary>The Escape key from one Escape byte.</summary>
    public static FzfKeyEvent Escape => Key("\e", FzfKey.Escape);
}
