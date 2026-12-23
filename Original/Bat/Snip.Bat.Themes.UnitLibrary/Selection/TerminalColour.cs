using System.Globalization;

namespace Snip.Bat.Themes.Selection;

/// <summary>A colour a terminal answers a colour query with, 16 bits a channel. Translated from the xterm-color crate 1.0.2 (MIT, Bat.md).</summary>
/// <param name="Red">The red channel.</param>
/// <param name="Green">The green channel.</param>
/// <param name="Blue">The blue channel.</param>
internal readonly record struct TerminalColour(ushort Red, ushort Green, ushort Blue)
{
    private const int LongestChannel = 4;

    /// <summary>Gets the perceived lightness (CIELAB's L*), from 0 for black to 1 for white.</summary>
    public float PerceivedLightness
    {
        get
        {
            float luminance = (0.2126f * Linear(Red)) + (0.7152f * Linear(Green)) + (0.0722f * Linear(Blue));
            float lightness = luminance <= 216f / 24389f ? luminance * (24389f / 27f) : (MathF.Cbrt(luminance) * 116f) - 16f;
            return lightness / 100f;
        }
    }

    /// <summary>Parses the X11 colour strings terminals answer with: <c>#rgb</c>, <c>rgb:r/g/b</c> and <c>rgba:r/g/b/a</c>, each channel 1 to 4 hexadecimal digits.</summary>
    /// <param name="text">The colour string.</param>
    /// <returns>The colour, without its alpha channel, or <see langword="null"/> when the text is not one.</returns>
    public static TerminalColour? Parse(string text)
    {
        if (text.StartsWith('#'))
        {
            return ParseSharp(text[1..]);
        }

        string[] parts = text.Split(':', 2);
        int channelCount = parts[0] switch
        {
            "rgb" => 3,
            "rgba" => 4,
            _ => 0,
        };
        return FromChannels(parts[^1].Split('/'), channelCount, ScaledChannel);
    }

    private static TerminalColour? ParseSharp(string digits)
    {
        int length = digits.Length / 3;
        return digits.Length % 3 == 0
            ? FromChannels([digits[..length], digits[length..(2 * length)], digits[(2 * length)..]], 3, LeadingBitsChannel)
            : null;
    }

    private static TerminalColour? FromChannels(string[] texts, int count, Func<string, ushort?> parse)
    {
        ushort?[] channels = [.. texts.Select(parse)];
        return channels.Length == count && channels.All(channel => channel is not null)
            ? new TerminalColour(channels[0]!.Value, channels[1]!.Value, channels[2]!.Value)
            : null;
    }

    // rgb: gives each channel as a fraction of the most its digits can say.
    private static ushort? ScaledChannel(string digits) =>
        ParseChannel(digits) is uint value ? (ushort)(ushort.MaxValue * value / ((1u << (4 * digits.Length)) - 1)) : null;

    // # gives each channel's most significant bits.
    private static ushort? LeadingBitsChannel(string digits) =>
        ParseChannel(digits) is uint value ? (ushort)(value << (4 * (LongestChannel - digits.Length))) : null;

    private static uint? ParseChannel(string digits) =>
        digits.Length <= LongestChannel && uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint value) ? value : null;

    // sRGB's gamma correction undone.
    private static float Linear(ushort channel)
    {
        float value = channel / (float)ushort.MaxValue;
        return value <= 0.04045f ? value / 12.92f : MathF.Pow((value + 0.055f) / 1.055f, 2.4f);
    }
}
