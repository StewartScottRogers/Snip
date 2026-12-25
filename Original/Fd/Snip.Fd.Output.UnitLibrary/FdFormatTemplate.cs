using System.Text;

namespace Snip.Fd.Output;

/// <summary>
/// A parsed <c>--format</c> template, as fd 10.5.2 reads it: the placeholders <c>{}</c>, <c>{/}</c>,
/// <c>{//}</c>, <c>{.}</c> and <c>{/.}</c>, <c>{{</c> and <c>}}</c> for literal braces, and any
/// other text printed as it is. A placeholder whose closing brace starts a <c>}}</c> is not a
/// placeholder: <c>{}}</c> prints <c>{}</c>.
/// </summary>
public sealed class FdFormatTemplate
{
    private const int LongestPlaceholder = 4;

    private static readonly Dictionary<string, FdFormatToken> Placeholders = new(StringComparer.Ordinal)
    {
        ["{}"] = FdFormatToken.Path,
        ["{/}"] = FdFormatToken.Basename,
        ["{//}"] = FdFormatToken.Parent,
        ["{.}"] = FdFormatToken.PathWithoutExtension,
        ["{/.}"] = FdFormatToken.BasenameWithoutExtension,
    };

    private FdFormatTemplate(IReadOnlyList<FdFormatFragment> fragments) => Fragments = fragments;

    /// <summary>The template's fragments, in order.</summary>
    public IReadOnlyList<FdFormatFragment> Fragments { get; }

    /// <summary>Parses a <c>--format</c> template. Every text is a valid template.</summary>
    /// <param name="template">The template text.</param>
    /// <returns>The parsed template.</returns>
    public static FdFormatTemplate Parse(string template)
    {
        ArgumentNullException.ThrowIfNull(template);
        List<FdFormatFragment> fragments = [];
        StringBuilder literal = new();
        int index = 0;
        while (index < template.Length)
        {
            index = ReadFragmentAt(template, index, literal, fragments);
        }

        FlushLiteral(literal, fragments);
        return new FdFormatTemplate(fragments);
    }

    /// <summary>
    /// Renders the template for one result. Each placeholder's text is joined again from its components with
    /// <paramref name="pathSeparator"/> when that is given; literal text is printed as it is, and so is a brace in the path.
    /// </summary>
    /// <param name="path">The result's path, as it would be printed without a template.</param>
    /// <param name="nativeSeparator">The platform's own directory separator.</param>
    /// <param name="pathSeparator">The <c>--path-separator</c> text, or <see langword="null"/>.</param>
    /// <returns>The rendered text, without a terminator.</returns>
    public string Render(string path, char nativeSeparator, string? pathSeparator)
    {
        ArgumentNullException.ThrowIfNull(path);
        StringBuilder rendered = new();
        foreach (FdFormatFragment fragment in Fragments)
        {
            rendered.Append(fragment.Token == FdFormatToken.Text
                ? fragment.Text
                : FdPathComponents.JoinWith(RenderPlaceholder(fragment.Token, path, nativeSeparator), nativeSeparator, pathSeparator));
        }

        return rendered.ToString();
    }

    private static string RenderPlaceholder(FdFormatToken token, string path, char nativeSeparator) => token switch
    {
        FdFormatToken.Basename => FdPathText.Basename(path, nativeSeparator),
        FdFormatToken.Parent => FdPathText.Parent(path, nativeSeparator),
        FdFormatToken.PathWithoutExtension => FdPathText.RemoveExtension(path, nativeSeparator),
        FdFormatToken.BasenameWithoutExtension => FdPathText.BasenameWithoutExtension(path, nativeSeparator),
        _ => path,
    };

    private static int ReadFragmentAt(string template, int index, StringBuilder literal, List<FdFormatFragment> fragments)
    {
        char character = template[index];
        if (IsDoubledBrace(template, index))
        {
            literal.Append(character);
            return index + 2;
        }

        if (character == '{' && TryReadPlaceholder(template, index, out FdFormatToken token, out int end))
        {
            FlushLiteral(literal, fragments);
            fragments.Add(new FdFormatFragment(token, string.Empty));
            return end + 1;
        }

        literal.Append(character);
        return index + 1;
    }

    private static bool IsDoubledBrace(string template, int index) =>
        template[index] is '{' or '}' && index + 1 < template.Length && template[index + 1] == template[index];

    private static bool TryReadPlaceholder(string template, int index, out FdFormatToken token, out int end)
    {
        token = FdFormatToken.Text;
        // Looking no further than the longest placeholder reaches keeps a template of many braces cheap to read.
        end = template.IndexOf('}', index, Math.Min(LongestPlaceholder, template.Length - index));
        if (end < 0 || IsDoubledBrace(template, end))
        {
            return false;
        }

        return Placeholders.TryGetValue(template[index..(end + 1)], out token);
    }

    private static void FlushLiteral(StringBuilder literal, List<FdFormatFragment> fragments)
    {
        if (literal.Length > 0)
        {
            fragments.Add(new FdFormatFragment(FdFormatToken.Text, literal.ToString()));
            literal.Clear();
        }
    }
}
