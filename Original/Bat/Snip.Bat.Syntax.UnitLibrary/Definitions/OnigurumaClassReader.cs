using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>Translates one Oniguruma character class into a .NET pattern that matches the same one character. Ruby
/// nests classes (<c>[^[ab]c]</c> is any character but a, b and c) and intersects them (<c>[a-z&amp;&amp;[^aeiou]]</c>);
/// .NET reads neither, so a nested class is merged into the one around it where that says the same, and becomes an
/// alternative or a lookahead where it does not. .NET matches UTF-16 code units, so a character past U+FFFF, alone or
/// ending a range, becomes an alternative of its own.</summary>
/// <param name="pattern">The whole pattern.</param>
/// <param name="position">The index of the class's opening bracket.</param>
/// <param name="readEscape">Translates the escape or <c>[:name:]</c> bracket at an index, or returns <see langword="null"/> when there is none.</param>
internal sealed class OnigurumaClassReader(string pattern, int position, Func<int, (string Content, int Length)?> readEscape)
{
    private const string AnyCharacter = @"(?:[\uD800-\uDBFF][\uDC00-\uDFFF]|(?<![\uD800-\uDBFF])[\s\S])";
    private const int LastUnitCodePoint = 0xFFFF;

    // A character, or a range of two, each written out or as \x{hex}.
    private static readonly Regex CodePointsSyntax = new(
        @"\G(?<first>\\x\{[0-9a-fA-F]{1,6}\}|[\uD800-\uDBFF][\uDC00-\uDFFF]|[^\\\[\]])(?:-(?<last>\\x\{[0-9a-fA-F]{1,6}\}|[\uD800-\uDBFF][\uDC00-\uDFFF]))?",
        RegexOptions.CultureInvariant);

    /// <summary>Gets the index just past what was read.</summary>
    public int Position { get; private set; } = position;

    /// <summary>Reads the class at <see cref="Position"/>.</summary>
    /// <returns>The .NET pattern; a class without its closing bracket is copied without one, so compiling it fails.</returns>
    public string ReadClass()
    {
        ClassBody body = ReadBody();
        return body.Terms.Count == 1 && body.Terms[0].Nested.Count == 0
            ? (body.Negated ? "[^" : "[") + body.Terms[0].Content + (body.Closed ? "]" : string.Empty)
            : Combine(body);
    }

    private static string Combine(ClassBody body)
    {
        string all = string.Concat(body.Terms.SkipLast(1).Select(term => "(?=" + term.ToPattern() + ")")) + body.Terms[^1].ToPattern();
        return body.Negated ? "(?:(?!" + all + ")" + AnyCharacter + ")" : "(?:" + all + ")";
    }

    private ClassBody ReadBody()
    {
        Position++;
        bool negated = TrySkip("^");
        List<ClassTerm> terms = [new ClassTerm()];
        if (TrySkip("]"))
        {
            terms[0].Append(@"\]");
        }

        while (Position < pattern.Length && pattern[Position] != ']')
        {
            if (TrySkip("&&"))
            {
                terms.Add(new ClassTerm());
            }
            else
            {
                ReadItem(terms[^1]);
            }
        }

        return new ClassBody(negated, terms, TrySkip("]"));
    }

    private void ReadItem(ClassTerm term)
    {
        if (TryReadPastLastUnit(term))
        {
            return;
        }

        if (readEscape(Position) is (string content, int length))
        {
            Position += length;
            term.Append(content);
        }
        else if (pattern[Position] == '[')
        {
            ReadNested(term);
        }
        else
        {
            term.Append(pattern[Position].ToString());
            Position++;
        }
    }

    private bool TryReadPastLastUnit(ClassTerm term)
    {
        Match range = CodePointsSyntax.Match(pattern, Position);
        if (!range.Success)
        {
            return false;
        }

        int first = CodePoint(range.Groups["first"].Value);
        int last = range.Groups["last"].Success ? CodePoint(range.Groups["last"].Value) : first;
        if (last <= LastUnitCodePoint)
        {
            return false;
        }

        Position += range.Length;
        if (first <= LastUnitCodePoint)
        {
            term.Append(string.Create(CultureInfo.InvariantCulture, $@"\u{first:X4}-\uD7FF\uE000-\uFFFF"));
        }

        term.Nested.Add(SurrogatePairs(Math.Max(first, LastUnitCodePoint + 1), last));
        return true;
    }

    private static int CodePoint(string text) =>
        text.StartsWith(@"\x", StringComparison.Ordinal) ? Convert.ToInt32(text[3..^1], 16) : char.ConvertToUtf32(text, 0);

    private static string SurrogatePairs(int first, int last)
    {
        string from = char.ConvertFromUtf32(first);
        string to = char.ConvertFromUtf32(last);
        if (from[0] == to[0])
        {
            return $"{Unit(from[0])}[{Unit(from[1])}-{Unit(to[1])}]";
        }

        string between = to[0] - from[0] > 1 ? $@"|[{Unit((char)(from[0] + 1))}-{Unit((char)(to[0] - 1))}][\uDC00-\uDFFF]" : string.Empty;
        return $@"(?:{Unit(from[0])}[{Unit(from[1])}-\uDFFF]{between}|{Unit(to[0])}[\uDC00-{Unit(to[1])}])";
    }

    private static string Unit(char unit) => string.Create(CultureInfo.InvariantCulture, $@"\u{(int)unit:X4}");

    private void ReadNested(ClassTerm term)
    {
        int start = Position;
        ClassBody body = ReadBody();
        if (!body.Negated && body.Terms.Count == 1)
        {
            term.Merge(body.Terms[0]);
            return;
        }

        Position = start;
        term.Nested.Add(ReadClass());
    }

    private bool TrySkip(string expected)
    {
        bool found = string.CompareOrdinal(pattern, Position, expected, 0, expected.Length) == 0;
        Position += found ? expected.Length : 0;
        return found;
    }

    private sealed record ClassBody(bool Negated, IReadOnlyList<ClassTerm> Terms, bool Closed);

    // One side of an intersection: plain class content and the nested classes that cannot be merged into it.
    private sealed class ClassTerm
    {
        private readonly StringBuilder content = new();
        private bool endsInHyphen;

        public List<string> Nested { get; } = [];

        public string Content => content.ToString();

        public void Append(string item)
        {
            content.Append(item);
            endsInHyphen = item == "-";
        }

        // A hyphen at either edge of the merged content is a literal, not a range.
        public void Merge(ClassTerm nested)
        {
            EscapeLastHyphen();
            nested.EscapeLastHyphen();
            string merged = nested.Content;
            content.Append(merged.StartsWith('-') ? "\\" : string.Empty).Append(merged);
            Nested.AddRange(nested.Nested);
        }

        public string ToPattern()
        {
            IEnumerable<string> own = content.Length > 0 ? ["[" + Content + "]"] : [];
            string[] alternatives = [.. own, .. Nested];
            return alternatives.Length == 1 ? alternatives[0] : "(?:" + string.Join('|', alternatives) + ")";
        }

        private void EscapeLastHyphen()
        {
            if (endsInHyphen)
            {
                content.Insert(content.Length - 1, '\\');
                endsInHyphen = false;
            }
        }
    }
}
