// Ported to C# from resolve.go of go.yaml.in/yaml/v3 v3.0.6 (Apache-2.0, Canonical Ltd), and changed. See Snip.Miller.Yaml.UnitLibrary/Licences.
using System.Buffers;
using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Miller.Records;
using Snip.Miller.Yaml;
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>Says what a scalar's text means, as mlr's YAML library does: null, a boolean, a number, a timestamp or text, by its tag, its quotes and its characters.</summary>
internal static class YamlScalarResolver
{
    /// <summary>The key whose value is merged into the mapping that holds it.</summary>
    public const string MergeKey = "<<";

    private const string TextTag = "!!str";
    private const string MergeTag = "!!merge";
    private const string BinaryTag = "!!binary";
    private const string FloatTag = "!!float";
    private const string TimestampTag = "!!timestamp";

    // By YamlScalarKind.
    private static readonly string[] TagsOfKinds = ["!!null", TextTag, "!!int", "!!int", FloatTag, "!!bool", TimestampTag];
    private static readonly string[] CheckedTags = ["!!null", "!!int", FloatTag, "!!bool", TimestampTag];

    private static readonly SearchValues<char> NumberStarts = SearchValues.Create("+-0123456789");
    private static readonly SearchValues<char> SpacesDotNetSkips = SearchValues.Create(" \t");

    private static readonly Regex Number = new(@"^[-+]?(\.[0-9]+|[0-9]+(\.[0-9]*)?)([eE][-+]?[0-9]+)?\z", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);

    // Go's own reader of floats, used only after a leading dot, takes a _ between two digits.
    private static readonly Regex DottedNumber = new(@"^\.[0-9]+(_[0-9]+)*([eE][-+]?[0-9]+(_[0-9]+)*)?\z", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);

    private static readonly Dictionary<string, YamlScalarValue> Words = WordsOf(
        ("true True TRUE", YamlScalarValue.FromBoolean(true)),
        ("false False FALSE", YamlScalarValue.FromBoolean(false)),
        (" ~ null Null NULL", YamlScalarValue.Null),
        (".nan .NaN .NAN", YamlScalarValue.FromFloat(double.NaN)),
        (".inf .Inf .INF +.inf +.Inf +.INF", YamlScalarValue.FromFloat(double.PositiveInfinity)),
        ("-.inf -.Inf -.INF", YamlScalarValue.FromFloat(double.NegativeInfinity)));

    /// <summary>Decodes a scalar.</summary>
    /// <param name="node">The scalar.</param>
    /// <returns>Its value.</returns>
    /// <exception cref="YamlException">The text is not what its tag says.</exception>
    public static YamlScalarValue Resolve(YamlScalarNode node)
    {
        if (node.Tag is null)
        {
            return node.Style == YamlScalarStyle.Plain ? ResolvePlain(node.Value, readsTimestamps: true) : YamlScalarValue.FromText(node.Value);
        }

        string? checkedTag = Array.Find(CheckedTags, node.Tag.Is);
        return checkedTag is not null ? ResolveTagged(node.Value, checkedTag)
            : YamlScalarValue.FromText(node.Tag.Is(BinaryTag) ? DecodeBase64(node.Value) : node.Value);
    }

    /// <summary>Tells whether a node is a <c>&lt;&lt;</c> key, which merges its value.</summary>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> for a plain <c>&lt;&lt;</c> or one tagged <c>!!merge</c>.</returns>
    public static bool IsMergeKey(YamlNode key) =>
        key is YamlScalarNode { Value: MergeKey } scalar && (scalar.Tag?.Is(MergeTag) ?? scalar.Style == YamlScalarStyle.Plain);

    /// <summary>Tells whether the library takes a key for text or a merge by its tag; a mapping with only such keys holds text keys.</summary>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key's tag, written or found, is <c>!!str</c> or <c>!!merge</c>.</returns>
    public static bool HasTextTag(YamlNode key)
    {
        YamlNode node = key is YamlAliasNode alias ? alias.Target : key;
        return node.Tag is null
            ? node is YamlScalarNode scalar && Resolve(scalar).Kind == YamlScalarKind.Text
            : node.Tag.Is(TextTag) || node.Tag.Is(MergeTag);
    }

    private static Dictionary<string, YamlScalarValue> WordsOf(params (string Words, YamlScalarValue Value)[] groups) =>
        groups.SelectMany(group => group.Words.Split(' '), (group, word) => KeyValuePair.Create(word, group.Value)).ToDictionary(StringComparer.Ordinal);

    private static YamlScalarValue ResolveTagged(string text, string tag)
    {
        YamlScalarValue value = ResolvePlain(text, readsTimestamps: tag == TimestampTag);
        string foundTag = value.Kind == YamlScalarKind.Text && text == MergeKey ? MergeTag : TagsOfKinds[(int)value.Kind];
        if (foundTag == tag)
        {
            return value;
        }

        return tag == FloatTag && value.Kind == YamlScalarKind.Integer
            ? YamlScalarValue.FromFloat((double)value.Whole)
            : throw new YamlException($"yaml: cannot decode {foundTag} `{text}` as a {tag}");
    }

    private static YamlScalarValue ResolvePlain(string text, bool readsTimestamps)
    {
        if (Words.TryGetValue(text, out YamlScalarValue? word))
        {
            return word;
        }

        YamlScalarValue? number = text[0] == '.' ? ParseFloat(text, DottedNumber)
            : NumberStarts.Contains(text[0]) ? ParseNumberOrTimestamp(text, readsTimestamps)
            : null;
        return number ?? YamlScalarValue.FromText(text);
    }

    private static YamlScalarValue? ParseNumberOrTimestamp(string text, bool readsTimestamps)
    {
        YamlScalarValue? timestamp = readsTimestamps ? YamlTimestampText.Parse(text) : null;
        if (timestamp is not null)
        {
            return timestamp;
        }

        string digits = WithoutUnderscores(text);
        return YamlIntegerText.Parse(digits) ?? ParseFloat(digits, Number);
    }

    // A number too large for a float stays text.
    private static YamlScalarValue? ParseFloat(string text, Regex pattern)
    {
        double value = pattern.IsMatch(text) ? double.Parse(WithoutUnderscores(text), NumberStyles.Float, CultureInfo.InvariantCulture) : double.NaN;
        return double.IsFinite(value) ? YamlScalarValue.FromFloat(value) : null;
    }

    private static string WithoutUnderscores(string text) => text.Replace("_", string.Empty, StringComparison.Ordinal);

    // Go skips line breaks inside base64, and .NET skips spaces and tabs too.
    private static string DecodeBase64(string text)
    {
        byte[] bytes = new byte[text.Length];
        return !text.AsSpan().ContainsAny(SpacesDotNetSkips) && Convert.TryFromBase64String(text, bytes, out int length)
            ? MillerTextEncoding.Instance.GetString(bytes, 0, length)
            : throw new YamlException("yaml: !!binary value contains invalid base64 data");
    }
}
