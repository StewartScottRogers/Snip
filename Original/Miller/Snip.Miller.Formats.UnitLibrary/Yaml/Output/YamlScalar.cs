using System.Text;
using System.Text.Unicode;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>
/// One scalar with the style mlr 6.24.0 writes it in. mlr gives each key and value to its YAML library, reads the result
/// back, and writes that; the style is what comes out of both steps (<c>stringv</c> and <c>node</c> in <c>encode.go</c>,
/// Apache-2.0, and <c>yaml_emitter_select_scalar_style</c> in <c>emitterc.go</c>, MIT, of <c>go.yaml.in/yaml/v3</c> 3.0.6).
/// </summary>
/// <param name="Text">The text, before quotes and escapes; base64 for bytes that are not UTF-8.</param>
/// <param name="Style">The style.</param>
/// <param name="IsMultiline">Whether the text has a line break.</param>
/// <param name="IsBinary">Whether the text is base64 and has the tag <c>!!binary</c>.</param>
internal readonly record struct YamlScalar(string Text, YamlScalarStyle Style, bool IsMultiline = false, bool IsBinary = false)
{
    /// <summary>The tag of base64 text.</summary>
    public const string BinaryTag = "!!binary";

    private const int LongestSimpleKeyBytes = 128;
    private const int Base64LineLength = 70;

    // The library writes a literal block it cannot read back when its first line starts with a tab, and mlr stops there.
    private const string TabMessage = "mlr: yaml: line 2: found a tab character where an indentation space is expected\nmlr: exiting due to data error";

    /// <summary>Gets a value indicating whether the scalar can be a key without a <c>?</c> before it.</summary>
    public bool IsSimpleKey => !this.IsMultiline && Encoding.UTF8.GetByteCount(this.Text) + (this.IsBinary ? BinaryTag.Length : 0) <= LongestSimpleKeyBytes;

    /// <summary>Gives the scalar for a value that is neither a map nor an array. A number is written from its value, not its input text.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The scalar.</returns>
    /// <exception cref="MillerFormatException">mlr cannot write the text.</exception>
    public static YamlScalar OfValue(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Absent or MillerValueKind.Null => new YamlScalar("null", YamlScalarStyle.Plain),
        MillerValueKind.Boolean => new YamlScalar(value.OutputText, YamlScalarStyle.Plain),
        MillerValueKind.Int => new YamlScalar(MillerNumberFormatter.FormatInt(value.IntValue), YamlScalarStyle.Plain),
        MillerValueKind.Float => new YamlScalar(YamlFloatText.Of(value.FloatValue), YamlScalarStyle.Plain),
        _ => OfText(value.OutputText),
    };

    /// <summary>Gives the scalar for a text, quoted when it would read back as anything else.</summary>
    /// <param name="text">The text; a byte that is not UTF-8 is a lone surrogate, U+DC80 for 0x80 to U+DCFF for 0xFF.</param>
    /// <returns>The scalar.</returns>
    /// <exception cref="MillerFormatException">mlr cannot write the text: it has two lines or more and starts with a tab.</exception>
    public static YamlScalar OfText(string text)
    {
        if (text.AsSpan().ContainsAnyInRange('\ud800', '\udfff'))
        {
            byte[] bytes = BytesOf(text);
            if (!Utf8.IsValid(bytes))
            {
                return OfBytes(bytes);
            }

            text = Encoding.UTF8.GetString(bytes);
        }

        if (text.Length == 0)
        {
            return new YamlScalar(text, YamlScalarStyle.DoubleQuoted);
        }

        YamlTextShape shape = YamlTextShape.Of(text);
        YamlScalarStyle style = StyleOf(text, shape);
        return style == YamlScalarStyle.Literal && text[0] == '\t'
            ? throw new MillerFormatException(TabMessage)
            : new YamlScalar(text, style, shape.IsMultiline);
    }

    private static YamlScalarStyle StyleOf(string text, YamlTextShape shape)
    {
        if (text.Contains('\n', StringComparison.Ordinal))
        {
            return shape.AllowsLiteral ? YamlScalarStyle.Literal : YamlScalarStyle.DoubleQuoted;
        }

        if (!shape.AllowsSingleQuoted || YamlImplicitTypes.ReadsAsAnotherType(text))
        {
            return YamlScalarStyle.DoubleQuoted;
        }

        return shape.AllowsPlain ? YamlScalarStyle.Plain : YamlScalarStyle.SingleQuoted;
    }

    private static YamlScalar OfBytes(byte[] bytes)
    {
        string base64 = Convert.ToBase64String(bytes);
        return base64.Length <= Base64LineLength
            ? new YamlScalar(base64, YamlScalarStyle.Plain, IsBinary: true)
            : new YamlScalar(string.Concat(base64.Chunk(Base64LineLength).Select(line => new string(line) + "\n")), YamlScalarStyle.Literal, IsMultiline: true, IsBinary: true);
    }

    private static byte[] BytesOf(string text)
    {
        List<byte> bytes = new(text.Length);
        Span<byte> encoded = stackalloc byte[4];
        for (int index = 0; index < text.Length;)
        {
            char character = text[index];
            Rune.DecodeFromUtf16(text.AsSpan(index), out Rune rune, out int length);
            if (length == 1 && character is >= '\udc80' and <= '\udcff')
            {
                bytes.Add((byte)(character - '\udc00'));
            }
            else
            {
                bytes.AddRange(encoded[..rune.EncodeToUtf8(encoded)]);
            }

            index += length;
        }

        return [.. bytes];
    }
}
