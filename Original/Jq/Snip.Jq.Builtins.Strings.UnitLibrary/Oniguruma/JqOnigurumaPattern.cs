using System.Text.RegularExpressions;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// An Oniguruma pattern, in the Perl_NG syntax jq-1.8.2 compiles regexes with, translated into a .NET pattern whose
/// capturing groups are numbered as Oniguruma numbers them (ADR-0144).
/// </summary>
/// <param name="Pattern">The .NET pattern.</param>
/// <param name="GroupNames">Each capturing group's name, or null when unnamed, group 1 first.</param>
internal sealed record JqOnigurumaPattern(string Pattern, IReadOnlyList<string?> GroupNames)
{
    private const string AnyCharacter = @"(?:[\uD800-\uDBFF][\uDC00-\uDFFF]|.)";

    /// <summary>Translates a pattern.</summary>
    /// <param name="pattern">The Oniguruma pattern.</param>
    /// <param name="extended">Whether white space and <c>#</c> comments are ignored (the <c>x</c> modifier).</param>
    /// <returns>The translation.</returns>
    /// <exception cref="Evaluator.Engine.JqError">The pattern is one Oniguruma refuses, or uses what snip cannot translate.</exception>
    public static JqOnigurumaPattern Translate(string pattern, bool extended)
    {
        JqPatternReader reader = new(pattern);
        JqPatternWriter writer = new() { Extended = extended };
        Dictionary<char, Action> handlers = Handlers(reader, writer);
        while (!reader.AtEnd)
        {
            char character = reader.Next();
            if (writer.Extended && IsExtendedSpace(character))
            {
                continue;
            }

            if (handlers.TryGetValue(character, out Action? translate))
            {
                translate();
            }
            else
            {
                Literal(character, reader, writer);
            }
        }

        return new JqOnigurumaPattern(writer.Finish(), writer.GroupNames);
    }

    private static Dictionary<char, Action> Handlers(JqPatternReader reader, JqPatternWriter writer)
    {
        JqPatternEscapes escapes = new(reader, writer);
        JqPatternClasses classes = new(reader, writer, escapes);
        JqPatternGroups groups = new(reader, writer);
        JqPatternQuantifiers quantifiers = new(reader, writer);
        return new Dictionary<char, Action>
        {
            ['\\'] = escapes.Translate,
            ['['] = classes.Translate,
            ['('] = groups.Open,
            [')'] = writer.CloseGroup,
            ['*'] = () => quantifiers.Simple('*'),
            ['+'] = () => quantifiers.Simple('+'),
            ['?'] = () => quantifiers.Simple('?'),
            ['{'] = quantifiers.Interval,
            ['^'] = () => writer.Anchor("^"),
            ['$'] = () => writer.Anchor("$"),
            ['|'] = () => writer.Separator("|"),
            ['.'] = () => writer.Atom(AnyCharacter),
            ['#'] = () => Comment(reader, writer),
        };
    }

    private static bool IsExtendedSpace(char character) => character is ' ' or '\t' or '\n' or '\r' or '\f' or '\v';

    private static void Comment(JqPatternReader reader, JqPatternWriter writer)
    {
        if (writer.Extended)
        {
            reader.TakeWhile(character => character != '\n');
        }
        else
        {
            writer.Atom("\\#");
        }
    }

    private static void Literal(char character, JqPatternReader reader, JqPatternWriter writer)
    {
        bool pair = char.IsHighSurrogate(character) && char.IsLowSurrogate(reader.Peek());
        writer.Atom(pair ? $"(?:{character}{reader.Next()})" : Regex.Escape(character.ToString()));
    }
}
