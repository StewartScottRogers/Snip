using System.Text;

namespace Snip.Fd.Exec;

/// <summary>
/// One argument of an fd command, split into literal text and placeholders. <c>{{</c> and
/// <c>}}</c> stand for a literal brace; any other brace is literal text, and so is a placeholder
/// whose closing brace starts a <c>}}</c>: <c>{}}</c> is <c>{}</c>.
/// </summary>
public sealed class FdArgumentTemplate
{
    private static readonly (string Token, FdPlaceholder Placeholder)[] PlaceholderTokens =
    [
        ("{//}", FdPlaceholder.Parent),
        ("{/.}", FdPlaceholder.BasenameWithoutExtension),
        ("{/}", FdPlaceholder.Basename),
        ("{.}", FdPlaceholder.PathWithoutExtension),
        ("{}", FdPlaceholder.Path),
    ];

    private FdArgumentTemplate(IReadOnlyList<FdTemplateSegment> segments) => Segments = segments;

    /// <summary>The argument's pieces in order.</summary>
    public IReadOnlyList<FdTemplateSegment> Segments { get; }

    /// <summary>How many placeholders the argument holds.</summary>
    public int PlaceholderCount => Segments.Count(segment => segment.Placeholder is not null);

    /// <summary>Splits <paramref name="argument"/> into literal text and placeholders.</summary>
    /// <param name="argument">One argument as given after <c>--exec</c> or <c>--exec-batch</c>.</param>
    /// <returns>The argument's template.</returns>
    public static FdArgumentTemplate Parse(string argument)
    {
        ArgumentNullException.ThrowIfNull(argument);
        List<FdTemplateSegment> segments = [];
        StringBuilder literal = new();
        int index = 0;
        while (index < argument.Length)
        {
            index = ReadNext(argument, index, literal, segments);
        }

        AddLiteral(literal, segments);
        return new FdArgumentTemplate(segments);
    }

    /// <summary>The argument with every placeholder replaced by its part of <paramref name="path"/>.</summary>
    /// <param name="path">A result's path.</param>
    /// <param name="expander">Expands each placeholder.</param>
    /// <returns>The argument to pass to the command.</returns>
    public string Render(string path, FdPlaceholderExpander expander)
    {
        ArgumentNullException.ThrowIfNull(expander);
        StringBuilder rendered = new();
        foreach (FdTemplateSegment segment in Segments)
        {
            _ = segment.Placeholder is { } placeholder
                ? rendered.Append(expander.Expand(placeholder, path))
                : rendered.Append(segment.Text);
        }

        return rendered.ToString();
    }

    private static int ReadNext(string argument, int index, StringBuilder literal, List<FdTemplateSegment> segments)
    {
        ReadOnlySpan<char> rest = argument.AsSpan(index);
        if (rest.StartsWith("{{") || rest.StartsWith("}}"))
        {
            _ = literal.Append(rest[0]);
            return index + 2;
        }

        foreach ((string token, FdPlaceholder placeholder) in PlaceholderTokens)
        {
            if (rest.StartsWith(token))
            {
                // As fd reads it, a second closing brace makes the placeholder literal text: {}} is {}.
                if (rest[token.Length..].StartsWith("}"))
                {
                    _ = literal.Append(token);
                    return index + token.Length + 1;
                }

                AddLiteral(literal, segments);
                segments.Add(new FdTemplateSegment(string.Empty, placeholder));
                return index + token.Length;
            }
        }

        _ = literal.Append(rest[0]);
        return index + 1;
    }

    private static void AddLiteral(StringBuilder literal, List<FdTemplateSegment> segments)
    {
        if (literal.Length > 0)
        {
            segments.Add(new FdTemplateSegment(literal.ToString(), null));
            _ = literal.Clear();
        }
    }
}
