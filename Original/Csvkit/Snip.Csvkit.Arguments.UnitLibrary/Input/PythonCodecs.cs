using System.Globalization;
using System.Text;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Arguments.Input;

/// <summary>
/// Decodes a file's bytes as CPython 3.14's <c>open(path, encoding=...)</c> does with its default
/// <c>errors='strict'</c>: the codec is looked up by its Python name (ADR-0091), an unknown name raises
/// <c>LookupError</c>, and bytes the codec cannot decode raise <c>UnicodeDecodeError</c>
/// (<see cref="DecoderFallbackException"/>).
/// </summary>
public static class PythonCodecs
{
    private static readonly byte[] Utf8ByteOrderMark = [0xEF, 0xBB, 0xBF];
    private static readonly byte[] Utf16LittleEndianMark = [0xFF, 0xFE];
    private static readonly byte[] Utf16BigEndianMark = [0xFE, 0xFF];
    private static readonly byte[] Utf32LittleEndianMark = [0xFF, 0xFE, 0x00, 0x00];
    private static readonly byte[] Utf32BigEndianMark = [0x00, 0x00, 0xFE, 0xFF];

    private static readonly Dictionary<string, Func<byte[], string>> SignatureCodecs = new(StringComparer.Ordinal)
    {
        ["utf-8-sig"] = DecodeUtf8Signature,
        ["utf8-sig"] = DecodeUtf8Signature,
        ["utf-16"] = DecodeUtf16,
        ["utf16"] = DecodeUtf16,
        ["utf-32"] = DecodeUtf32,
        ["utf32"] = DecodeUtf32,
    };

    private static readonly Dictionary<string, Func<Encoding>> AliasCodecs = CreateAliasCodecs();

    static PythonCodecs() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    /// <summary>Decodes <paramref name="bytes"/> with the codec Python names <paramref name="encoding"/>.</summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <param name="encoding">The Python codec name, such as <c>utf-8-sig</c>, <c>latin-1</c> or <c>cp1252</c>.</param>
    /// <returns>The text.</returns>
    /// <exception cref="PythonException"><c>LookupError: unknown encoding: &lt;name&gt;</c>.</exception>
    /// <exception cref="DecoderFallbackException">The bytes are not valid in the codec (Python's <c>UnicodeDecodeError</c>).</exception>
    public static string Decode(byte[] bytes, string encoding)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        ArgumentNullException.ThrowIfNull(encoding);
        string name = Normalize(encoding);
        return SignatureCodecs.TryGetValue(name, out Func<byte[], string>? decode)
            ? decode(bytes)
            : Lookup(name, encoding).GetString(bytes);
    }

    /// <summary>
    /// Python's codec name normalisation (<c>encodings.normalize_encoding</c>), with a hyphen for its underscore: lower case,
    /// every run of characters other than ASCII letters, digits and <c>.</c> read as one hyphen, and none at either end.
    /// So <c>utf-8:</c>, an encoding with an empty error handler, is <c>utf-8</c>.
    /// </summary>
    /// <param name="encoding">The name as given.</param>
    /// <returns>The normalised name.</returns>
    internal static string Normalize(string encoding) =>
        string.Join('-', new string([.. encoding.ToLowerInvariant().Select(AsItselfOrSpace)]).Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static char AsItselfOrSpace(char character) =>
        char.IsAsciiLetterOrDigit(character) || character == '.' ? character : ' ';

    private static Dictionary<string, Func<Encoding>> CreateAliasCodecs()
    {
        Dictionary<string, Func<Encoding>> codecs = new(StringComparer.Ordinal);
        Add(codecs, StrictUtf8, "utf-8", "utf8", "u8", "utf", "cp65001");
        Add(codecs, () => new UnicodeEncoding(bigEndian: false, byteOrderMark: false, throwOnInvalidBytes: true), "utf-16-le", "utf-16le");
        Add(codecs, () => new UnicodeEncoding(bigEndian: true, byteOrderMark: false, throwOnInvalidBytes: true), "utf-16-be", "utf-16be");
        Add(codecs, () => new UTF32Encoding(bigEndian: false, byteOrderMark: false, throwOnInvalidCharacters: true), "utf-32-le", "utf-32le");
        Add(codecs, () => new UTF32Encoding(bigEndian: true, byteOrderMark: false, throwOnInvalidCharacters: true), "utf-32-be", "utf-32be");
        Add(codecs, () => Strict("iso-8859-1", "iso-8859-1"), "latin-1", "latin1", "l1", "iso8859-1", "iso-8859-1", "8859", "cp819", "latin");
        return codecs;
    }

    private static void Add(Dictionary<string, Func<Encoding>> codecs, Func<Encoding> create, params string[] names)
    {
        foreach (string name in names)
        {
            codecs[name] = create;
        }
    }

    private static Encoding Lookup(string name, string encoding) =>
        AliasCodecs.TryGetValue(name, out Func<Encoding>? create) ? create() : Strict(CodePageName(name), encoding);

    private static string CodePageName(string name) =>
        name.StartsWith("cp", StringComparison.Ordinal) ? name[2..] : name;

    private static Encoding Strict(string name, string encoding)
    {
        try
        {
            return int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out int codePage)
                ? Encoding.GetEncoding(codePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)
                : Encoding.GetEncoding(name, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException)
        {
            throw new PythonException("LookupError", $"unknown encoding: {encoding}");
        }
    }

    private static UTF8Encoding StrictUtf8() => new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private static string DecodeUtf8Signature(byte[] bytes) => StrictUtf8().GetString(WithoutPrefix(bytes, Utf8ByteOrderMark));

    private static string DecodeUtf16(byte[] bytes)
    {
        bool bigEndian = StartsWith(bytes, Utf16BigEndianMark);
        byte[] body = WithoutPrefix(WithoutPrefix(bytes, Utf16LittleEndianMark), Utf16BigEndianMark);
        return new UnicodeEncoding(bigEndian, byteOrderMark: false, throwOnInvalidBytes: true).GetString(body);
    }

    private static string DecodeUtf32(byte[] bytes)
    {
        bool bigEndian = StartsWith(bytes, Utf32BigEndianMark);
        byte[] body = WithoutPrefix(WithoutPrefix(bytes, Utf32LittleEndianMark), Utf32BigEndianMark);
        return new UTF32Encoding(bigEndian, byteOrderMark: false, throwOnInvalidCharacters: true).GetString(body);
    }

    private static bool StartsWith(byte[] bytes, byte[] prefix) => bytes.AsSpan().StartsWith(prefix);

    private static byte[] WithoutPrefix(byte[] bytes, byte[] prefix) =>
        StartsWith(bytes, prefix) ? bytes[prefix.Length..] : bytes;
}
