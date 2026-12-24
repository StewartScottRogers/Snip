using System.Text;

namespace Snip.Ripgrep.Printer.Colours;

/// <summary>A parsed <c>--hyperlink-format</c>: literal text and variables, or empty for no hyperlinks, as rg 16.0.0 reads it.</summary>
public sealed class HyperlinkFormat
{
    private const string Invalid = "invalid hyperlink format: ";

    private const string SchemeCharacters = "+-.";

    private readonly IReadOnlyList<HyperlinkFormatPart> parts;

    private HyperlinkFormat(IReadOnlyList<HyperlinkFormatPart> parts) => this.parts = parts;

    /// <summary>Whether the format is empty, so rg writes no hyperlinks.</summary>
    public bool IsEmpty => parts.Count == 0;

    /// <summary>The parts in order: each is literal text or a variable.</summary>
    public IReadOnlyList<HyperlinkFormatPart> Parts => parts;

    /// <summary>
    /// Reads a format: an alias (<see cref="HyperlinkAliases"/>), the empty string, or text with <c>{variable}</c>s,
    /// <c>{{</c> and <c>}}</c> for literal braces, that holds <c>{path}</c> and starts with a URL scheme.
    /// </summary>
    /// <param name="text">The <c>--hyperlink-format</c> value.</param>
    /// <param name="isWindows">Whether the process runs on Windows, which decides the <c>default</c> alias.</param>
    /// <returns>The format.</returns>
    /// <exception cref="HyperlinkFormatException">rg refuses the value; the message is rg's.</exception>
    public static HyperlinkFormat Parse(string text, bool isWindows)
    {
        string format = HyperlinkAliases.Resolve(text, isWindows);
        List<HyperlinkFormatPart> parts = ReadParts(format);
        if (format.Length > 0)
        {
            Validate(parts);
        }

        return new HyperlinkFormat(parts);
    }

    /// <summary>The hyperlink's URL for one printed path.</summary>
    /// <param name="values">What fills the variables.</param>
    /// <returns>The URL's bytes.</returns>
    public byte[] Render(HyperlinkValues values)
    {
        List<byte> url = [];
        foreach (HyperlinkFormatPart part in parts)
        {
            url.AddRange(part.Variable is { } variable ? Value(variable, values) : Encoding.UTF8.GetBytes(part.Text));
        }

        return [.. url];
    }

    /// <summary>The format as rg shows it: literal text as it is, and each variable by its name in braces.</summary>
    /// <returns>For example <c>file://{path}</c>.</returns>
    public override string ToString() => string.Concat(parts.Select(part => part.Variable is { } variable ? NameOf(variable) : part.Text));

    private static string NameOf(HyperlinkVariable variable) => variable switch
    {
        HyperlinkVariable.Path => "{path}",
        HyperlinkVariable.Line => "{line}",
        HyperlinkVariable.Column => "{column}",
        HyperlinkVariable.Host => "{host}",
        _ => "{wslprefix}",
    };

    private static byte[] Value(HyperlinkVariable variable, HyperlinkValues values) => variable switch
    {
        HyperlinkVariable.Path => values.EncodedPath,
        HyperlinkVariable.Line => Number(values.Line),
        HyperlinkVariable.Column => Number(values.Column),
        HyperlinkVariable.Host => Encoding.UTF8.GetBytes(values.Host),
        _ => Encoding.UTF8.GetBytes(values.WslPrefix),
    };

    private static byte[] Number(ulong? value) => Encoding.ASCII.GetBytes((value ?? 1).ToString(System.Globalization.CultureInfo.InvariantCulture));

    private static List<HyperlinkFormatPart> ReadParts(string format)
    {
        List<HyperlinkFormatPart> parts = [];
        StringBuilder literal = new();
        int index = 0;
        while (index < format.Length)
        {
            index = format[index] switch
            {
                '{' => ReadOpenBrace(format, index, literal, parts),
                '}' => ReadCloseBrace(format, index, literal),
                _ => Append(literal, format[index], index + 1),
            };
        }

        FlushLiteral(literal, parts);
        return parts;
    }

    private static int ReadOpenBrace(string format, int index, StringBuilder literal, List<HyperlinkFormatPart> parts)
    {
        if (IsDoubled(format, index))
        {
            return Append(literal, '{', index + 2);
        }

        int end = format.IndexOf('}', index + 1);
        if (end < 0)
        {
            throw new HyperlinkFormatException(Invalid + "unclosed variable: found '{' without a corresponding '}' following it");
        }

        FlushLiteral(literal, parts);
        parts.Add(new HyperlinkFormatPart(string.Empty, ReadVariable(format[(index + 1)..end])));
        return end + 1;
    }

    private static int ReadCloseBrace(string format, int index, StringBuilder literal) =>
        IsDoubled(format, index)
            ? Append(literal, '}', index + 2)
            : throw new HyperlinkFormatException(Invalid + "unopened variable: found '}' without a corresponding '{' preceding it");

    private static bool IsDoubled(string format, int index) => index + 1 < format.Length && format[index + 1] == format[index];

    private static int Append(StringBuilder literal, char character, int next)
    {
        literal.Append(character);
        return next;
    }

    private static void FlushLiteral(StringBuilder literal, List<HyperlinkFormatPart> parts)
    {
        if (literal.Length > 0)
        {
            parts.Add(new HyperlinkFormatPart(literal.ToString(), null));
            literal.Clear();
        }
    }

    private static HyperlinkVariable ReadVariable(string name) => name switch
    {
        "path" => HyperlinkVariable.Path,
        "line" => HyperlinkVariable.Line,
        "column" => HyperlinkVariable.Column,
        "host" => HyperlinkVariable.Host,
        "wslprefix" => HyperlinkVariable.WslPrefix,
        _ => throw new HyperlinkFormatException(Invalid + $"invalid hyperlink format variable: '{name}', choose from: path, line, column, host, wslprefix"),
    };

    private static void Validate(List<HyperlinkFormatPart> parts)
    {
        string? problem = Problem(parts.Select(part => part.Variable).OfType<HyperlinkVariable>().ToHashSet(), parts[0]);
        if (problem is not null)
        {
            throw new HyperlinkFormatException(Invalid + problem);
        }
    }

    // rg's checks in rg's order: some variable, {path}, {line} beside {column}, then the URL scheme.
    private static string? Problem(HashSet<HyperlinkVariable> variables, HyperlinkFormatPart first) =>
        variables.Count == 0 ? "at least a {path} variable is required in a hyperlink format, or otherwise use a valid alias: " + string.Join(", ", HyperlinkAliases.Names)
        : !variables.Contains(HyperlinkVariable.Path) ? "the {path} variable is required in a hyperlink format"
        : variables.Contains(HyperlinkVariable.Column) && !variables.Contains(HyperlinkVariable.Line) ? "the hyperlink format contains a {column} variable, but no {line} variable is present"
        : !StartsWithScheme(first) ? "the hyperlink format must start with a valid URL scheme, i.e., [0-9A-Za-z+-.]+:"
        : null;

    private static bool StartsWithScheme(HyperlinkFormatPart first)
    {
        int colon = first.Text.IndexOf(':', StringComparison.Ordinal);
        return colon > 0 && first.Text[..colon].All(character => char.IsAsciiLetterOrDigit(character) || SchemeCharacters.Contains(character, StringComparison.Ordinal));
    }
}
