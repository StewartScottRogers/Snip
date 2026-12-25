using System.Text;

namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// Miller's <c>base64_encode</c>, <c>base64_decode</c>, <c>hex_encode</c>, <c>hex_decode</c>,
/// <c>latin1_to_utf8</c> and <c>utf8_to_latin1</c>, ported from <c>pkg/bifs/base64.go</c>,
/// <c>pkg/bifs/hex.go</c>, <c>pkg/bifs/strings.go</c> and <c>pkg/lib/latin1.go</c>. The decoders give a bytes
/// value, which prints as lowercase hex; the encoders encode a string's UTF-8 bytes or a bytes value's own bytes;
/// the Latin-1 conversions leave bytes as they are, and convert the strings in a copy of a map or an array, but not its keys.
/// </summary>
internal static class EncodingFunctions
{
    private static readonly Encoding Latin1 = Encoding.Latin1;

    /// <summary>Adds the six encoding functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        RegisterEncoders(registry);
        RegisterDecoders(registry);
        RegisterLatin1Conversions(registry);
    }

    private static void RegisterEncoders(MillerFunctionRegistry registry)
    {
        registry.Register("base64_encode", call => EncodeBytes(call.Arguments[0], Convert.ToBase64String));
        registry.Register("hex_encode", call => EncodeBytes(call.Arguments[0], Convert.ToHexStringLower));
    }

    private static void RegisterDecoders(MillerFunctionRegistry registry)
    {
        registry.Register("base64_decode", call => DecodeToBytes(call.Arguments[0], DecodeBase64));
        registry.Register("hex_decode", call => DecodeToBytes(call.Arguments[0], DecodeHex));
    }

    private static void RegisterLatin1Conversions(MillerFunctionRegistry registry)
    {
        registry.Register("latin1_to_utf8", call => ConvertStrings(call.Arguments[0], Latin1ToUtf8));
        registry.Register("utf8_to_latin1", call => ConvertStrings(call.Arguments[0], Utf8ToLatin1));
    }

    private static MillerValue EncodeBytes(MillerValue input, Func<byte[], string> encode)
    {
        if (input.Kind == MillerValueKind.Bytes)
        {
            return MillerValue.FromString(encode(input.BytesValue.ToArray()));
        }

        return MillerStringText.IsStringOrEmpty(input) ? MillerValue.FromString(encode(MillerTextEncoding.Instance.GetBytes(input.OutputText))) : MillerValue.Error;
    }

    private static MillerValue DecodeToBytes(MillerValue input, Func<string, byte[]?> decode)
    {
        byte[]? bytes = MillerStringText.IsStringOrEmpty(input) ? decode(input.OutputText) : null;
        return bytes is null ? MillerValue.Error : MillerValue.FromBytes(bytes);
    }

    private static byte[]? DecodeBase64(string text)
    {
        byte[] buffer = new byte[text.Length];
        return Convert.TryFromBase64String(text, buffer, out int written) ? buffer[..written] : null;
    }

    private static byte[]? DecodeHex(string text)
    {
        try
        {
            return Convert.FromHexString(text);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static MillerValue ConvertStrings(MillerValue input, Func<string, string?> convert) => input.DeepCopy(scalar => ConvertString(scalar, convert));

    private static MillerValue ConvertString(MillerValue input, Func<string, string?> convert)
    {
        if (input.Kind != MillerValueKind.String)
        {
            return input;
        }

        string? converted = convert(input.OutputText);
        return converted is null ? MillerValue.Error : MillerValue.FromString(converted);
    }

    /// <summary>Reads each UTF-8 byte of <paramref name="text"/> as one Latin-1 character.</summary>
    private static string Latin1ToUtf8(string text) => Latin1.GetString(MillerTextEncoding.Instance.GetBytes(text));

    /// <summary>
    /// Gives the Latin-1 bytes of <paramref name="text"/>, or <see langword="null"/> when a character is not Latin-1. A byte from 80 on is
    /// held as <see cref="MillerTextEncoding"/> holds one outside UTF-8.
    /// </summary>
    private static string? Utf8ToLatin1(string text) => text.All(character => character <= '\u00ff') ? MillerTextEncoding.Instance.GetString(Latin1.GetBytes(text)) : null;
}
