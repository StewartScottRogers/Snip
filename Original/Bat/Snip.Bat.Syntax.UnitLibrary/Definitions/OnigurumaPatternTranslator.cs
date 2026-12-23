using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>Translates an Oniguruma pattern (Ruby syntax, as syntect compiles it) into a .NET pattern that
/// matches the same text, rewriting the constructs .NET lacks or reads differently: <c>\h</c> and <c>\H</c>,
/// <c>\p{...}</c> property names and <c>[:name:]</c> brackets, <c>\x{...}</c>, possessive quantifiers,
/// subexpression calls such as <c>\g&lt;1&gt;</c>, a quantifier straight after another, <c>^</c>, which Oniguruma never matches at the very end of a text after its last line break,
/// nested character classes and <c>&amp;&amp;</c> intersections, Ruby's <c>{,n}</c>, <c>{n}+</c> and <c>{n}?</c> intervals, and Ruby's <c>(?m)</c>, which is .NET's <c>(?s)</c>.
/// Every other construct, <c>\z</c> and <c>\A</c> among them, means the same in both and is copied.</summary>
public sealed class OnigurumaPatternTranslator
{
    private const string Quantifiers = "*+?";

    // Oniguruma reads a backslash before these as the letter alone; .NET refuses it.
    private const string LettersMeaningThemselves = "_ijlmoqEFIJLQTUV";

    // .NET's ^ also matches after a line break that ends the text; Oniguruma's does not.
    private const string LineStart = @"(?:^(?<!\n\z))";

    private readonly string pattern;
    private readonly StringBuilder output = new();
    private readonly Stack<int> groupStarts = new();
    private int position;
    private int lastAtomStart = -1;
    private int quantifiedEnd = -1;
    private bool extended;

    private OnigurumaPatternTranslator(string pattern) => this.pattern = pattern;

    /// <summary>Translates one pattern.</summary>
    /// <param name="pattern">The Oniguruma pattern.</param>
    /// <returns>The .NET pattern; a construct .NET cannot express is copied unchanged, so compiling it fails.</returns>
    public static string Translate(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return new OnigurumaPatternTranslator(OnigurumaSubexpressionCalls.WriteOut(pattern)).TranslateAll();
    }

    private static readonly Regex EscapeSyntax = new(@"\G\\(?:x\{[0-9a-fA-F]{1,6}\}|x[0-9a-fA-F]{0,2}|u[0-9a-fA-F]{4}|0[0-7]{0,2}|[1-9][0-9]*|k<[^>]*>|o\{[0-7]+\}|[pP]\{\^?[^}]*\}|.)?", RegexOptions.Singleline | RegexOptions.CultureInvariant);

    private static readonly Regex IntervalSyntax = new(@"\G\{(\d*)(,?)(\d*)\}", RegexOptions.CultureInvariant);

    private static readonly Regex InlineOptionSyntax = new(@"\G\(\?(?:#[^)]*|[imx]*(?:-[imx]*)?)\)", RegexOptions.CultureInvariant);

    private static readonly Regex GroupOpeningSyntax = new(@"\G\((?:\?(?:[imx]*(?:-[imx]*)?:|<[=!]?|[=!>']))?", RegexOptions.CultureInvariant);

    private static readonly Regex PosixBracketSyntax = new(@"\G\[:(\^?)([A-Za-z]+):\]", RegexOptions.CultureInvariant);

    private static readonly Regex PropertySyntax = new(@"^\\([pP])\{(\^?)([^}]*)\}$", RegexOptions.CultureInvariant);

    private string TranslateAll()
    {
        while (position < pattern.Length)
        {
            TranslateNext();
        }

        return output.ToString();
    }

    private char Peek() => position < pattern.Length ? pattern[position] : '\0';

    private void TranslateNext()
    {
        char character = pattern[position];
        if (character == '\\')
        {
            TranslateEscape();
            return;
        }

        if (character == '[')
        {
            TranslateClass();
            return;
        }

        TranslateGroupOrQuantifier(character);
    }

    private void TranslateGroupOrQuantifier(char character)
    {
        if (character == '(')
        {
            OpenGroup();
        }
        else if (character == ')')
        {
            CloseGroup();
        }
        else if (character == '{')
        {
            TranslateBrace();
        }
        else
        {
            TranslateQuantifierOrLiteral(character);
        }
    }

    private void TranslateQuantifierOrLiteral(char character)
    {
        if (Quantifiers.Contains(character, StringComparison.Ordinal))
        {
            position++;
            ApplyQuantifier(character.ToString(), interval: false, exact: false);
            return;
        }

        if (character == '^')
        {
            TranslateLineStart();
            return;
        }

        CopyLiteral();
    }

    private void TranslateLineStart()
    {
        lastAtomStart = output.Length;
        output.Append(LineStart);
        position++;
    }

    private void ApplyQuantifier(string quantifier, bool interval, bool exact)
    {
        if (lastAtomStart < 0)
        {
            output.Append(quantifier);
            return;
        }

        if (quantifiedEnd == output.Length)
        {
            WrapLastAtom("(?:");
        }

        output.Append(quantifier);
        if (interval && IsRubyIntervalSuffix(exact))
        {
            WrapLastAtom("(?:");
            return;
        }

        ApplyQuantifierSuffix();
        quantifiedEnd = output.Length;
    }

    private bool IsRubyIntervalSuffix(bool exact) => Peek() == '+' || (exact && Peek() == '?');

    private void ApplyQuantifierSuffix()
    {
        char next = Peek();
        if (next == '+')
        {
            position++;
            WrapLastAtom("(?>");
        }
        else if (next == '?')
        {
            position++;
            output.Append('?');
        }
    }

    private void WrapLastAtom(string opening)
    {
        output.Insert(lastAtomStart, opening).Append(')');
    }

    private void TranslateBrace()
    {
        Match interval = IntervalSyntax.Match(pattern, position);
        if (!interval.Success || interval.Groups[1].Length + interval.Groups[3].Length == 0)
        {
            CopyLiteral();
            return;
        }

        position += interval.Length;
        string minimum = interval.Groups[1].Length == 0 ? "0" : interval.Groups[1].Value;
        bool exact = interval.Groups[2].Length == 0;
        ApplyQuantifier($"{{{minimum}{interval.Groups[2].Value}{interval.Groups[3].Value}}}", interval: true, exact);
    }

    private void TranslateEscape()
    {
        string escape = EscapeSyntax.Match(pattern, position).Value;
        position += escape.Length;
        lastAtomStart = output.Length;
        output.Append(TranslateEscapeText(escape, insideClass: false));
    }

    private static string TranslateEscapeText(string escape, bool insideClass)
    {
        if (escape == @"\h")
        {
            return insideClass ? "0-9a-fA-F" : "[0-9a-fA-F]";
        }

        if (escape == @"\H" && !insideClass)
        {
            return "[^0-9a-fA-F]";
        }

        return TranslateLongEscape(escape, insideClass);
    }

    private static string TranslateLongEscape(string escape, bool insideClass)
    {
        if (escape.StartsWith(@"\x{", StringComparison.Ordinal))
        {
            return TranslateCodePoint(escape);
        }

        if (escape.Length == 2 && LettersMeaningThemselves.Contains(escape[1], StringComparison.Ordinal))
        {
            return escape[1..];
        }

        return PropertySyntax.IsMatch(escape) ? TranslateProperty(escape, insideClass) : escape;
    }

    private static string TranslateCodePoint(string escape)
    {
        int codePoint = Convert.ToInt32(escape[3..^1], 16);
        string text = char.ConvertFromUtf32(codePoint);
        return text.Length == 1 ? $@"\u{codePoint:X4}" : $@"(?:\u{(int)text[0]:X4}\u{(int)text[1]:X4})";
    }

    private static string TranslateProperty(string escape, bool insideClass)
    {
        Match property = PropertySyntax.Match(escape);
        bool negated = (property.Groups[1].Value == "P") != (property.Groups[2].Length > 0);
        return TranslateClassName(property.Groups[3].Value, negated, insideClass) ?? escape;
    }

    private static string? TranslateClassName(string name, bool negated, bool insideClass)
    {
        if (insideClass)
        {
            return negated ? OnigurumaPropertyNames.NegatedContent(name) : OnigurumaPropertyNames.Content(name);
        }

        return (negated ? "[^" : "[") + OnigurumaPropertyNames.Content(name) + "]";
    }

    private void TranslateClass()
    {
        OnigurumaClassReader reader = new(pattern, position, ReadClassEscape);
        lastAtomStart = output.Length;
        output.Append(reader.ReadClass());
        position = reader.Position;
    }

    // An escape or a [:name:] bracket inside a class, or null for any other character.
    private (string Content, int Length)? ReadClassEscape(int index)
    {
        if (pattern[index] == '\\')
        {
            string escape = EscapeSyntax.Match(pattern, index).Value;
            return (TranslateEscapeText(escape, insideClass: true), escape.Length);
        }

        Match posix = PosixBracketSyntax.Match(pattern, index);
        return posix.Success ? (TranslateBracket(posix), posix.Length) : null;
    }

    private static string TranslateBracket(Match posix) => posix.Groups[1].Length == 0
        ? OnigurumaPropertyNames.BracketContent(posix.Groups[2].Value)
        : OnigurumaPropertyNames.NegatedContent(posix.Groups[2].Value) ?? posix.Value;

    private void OpenGroup()
    {
        Match options = InlineOptionSyntax.Match(pattern, position);
        if (options.Success)
        {
            position += options.Length;
            lastAtomStart = -1;
            output.Append(TranslateOptions(options.Value));
            return;
        }

        string opening = GroupOpeningSyntax.Match(pattern, position).Value;
        position += opening.Length;
        groupStarts.Push(output.Length);
        output.Append(TranslateOptions(opening));
    }

    private string TranslateOptions(string group)
    {
        if (group.StartsWith("(?#", StringComparison.Ordinal))
        {
            return group;
        }

        int dash = group.IndexOf('-', StringComparison.Ordinal);
        string on = dash < 0 ? group : group[..dash];
        string off = dash < 0 ? "" : group[dash..];
        extended = on.Contains('x', StringComparison.Ordinal) || (extended && !off.Contains('x', StringComparison.Ordinal));
        return group.Replace('m', 's');
    }

    private void CloseGroup()
    {
        lastAtomStart = groupStarts.Count > 0 ? groupStarts.Pop() : -1;
        output.Append(')');
        position++;
    }

    private void CopyLiteral()
    {
        char character = pattern[position];
        if (extended && character == '#')
        {
            CopyComment();
            return;
        }

        if (!extended || !char.IsWhiteSpace(character))
        {
            lastAtomStart = output.Length;
        }

        output.Append(character);
        position++;
    }

    private void CopyComment()
    {
        int end = pattern.IndexOf('\n', position);
        int stop = end < 0 ? pattern.Length : end;
        output.Append(pattern, position, stop - position);
        position = stop;
    }
}
