using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.RustRegex.Structure;

/// <summary>Reads the parts of a pattern from left to right. What is not valid is passed over or taken for text.</summary>
/// <param name="pattern">The pattern.</param>
/// <param name="flags">The flags it starts with.</param>
internal sealed class RustPatternReader(string pattern, RustSyntaxFlags flags)
{
    private const string Operators = "*+?{";

    private static readonly Regex GroupOpening = new(
        @"\G\((?:\?(?:P?<[^>()]*>|(?<flags>[a-zA-Z-]*)(?<end>[:)])))?", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);

    private static readonly Regex Count = new(
        @"\G\{\s*(?<minimum>[0-9]+)\s*(?<comma>,\s*(?<maximum>[0-9]+)?\s*)?\}", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);

    private static readonly Regex Assertion = new(@"\G\\(?:b\{[a-z-]+\}|[bBAz<>])", RegexOptions.CultureInvariant);

    private static readonly RustClass AnyCharacter = new(CharacterSet.Of((0, CharacterSet.LastCodePoint)), IsBytes: false);
    private static readonly RustClass AnyByte = new(CharacterSet.Of((0, byte.MaxValue)), IsBytes: true);
    private static readonly RustClass AnyCharacterInLine = AnyCharacter with { Set = AnyCharacter.Set.Without("\n") };
    private static readonly RustClass AnyByteInLine = AnyByte with { Set = CharacterSet.Of((0, '\n' - 1), ('\n' + 1, byte.MaxValue)) };

    private readonly RustClassReader classes = new(pattern);
    private readonly Stack<OpenGroup> outer = new();
    private OpenGroup group = new(0, 0, IsCapture: false, flags);
    private RustSyntaxFlags flags = flags;
    private RegexFault? unbalanced;
    private int index;

    /// <summary>Reads the pattern.</summary>
    public RustPattern Read()
    {
        while (index < pattern.Length && !classes.HasTooManyRanges)
        {
            ReadNext();
        }

        CloseOpenGroups();

        ReadPart whole = group.Finish(index);
        return new RustPattern(whole.Node, whole.Nested?.FindPast(RustPattern.NestingLimit), classes.HasTooManyRanges) { UnbalancedGroup = unbalanced };
    }

    /// <summary>Ends the groups still open at the end of the pattern, the innermost of which the regex crate names.</summary>
    private void CloseOpenGroups()
    {
        if (outer.Count > 0)
        {
            unbalanced ??= new RegexFault("unclosed group", group.Start, 1);
        }

        while (outer.Count > 0)
        {
            CloseGroup(index);
        }
    }

    private void ReadNext()
    {
        switch (pattern[index])
        {
            case '(':
                OpenNext();
                break;
            case ')':
                CloseGroup(index++);
                break;
            case '|':
                group.EndChoice(index++);
                break;
            case char other when Operators.Contains(other, StringComparison.Ordinal):
                Repeat();
                break;
            default:
                ReadAtom();
                break;
        }
    }

    private void OpenNext()
    {
        int start = index;
        // Only a group that starts with "(?" has a name or flags; matching each plain one would take most of the time deep nesting takes.
        if (index + 1 < pattern.Length && pattern[index + 1] == '?')
        {
            OpenSpecial();
            return;
        }

        index++;
        Open(start, isCapture: true, flags);
    }

    /// <summary>Reads what starts with <c>(?</c>: a group with a name or flags, or flags that stand alone.</summary>
    private void OpenSpecial()
    {
        Match opening = GroupOpening.Match(pattern, index);
        int start = index;
        index += opening.Length;
        RustSyntaxFlags before = flags;
        flags = flags.With(opening.Groups["flags"].Value);
        if (opening.Groups["end"].Value == ")")
        {
            // The flags hold up to the end of the group they are in. The regex crate counts them as a part of it.
            group.Add(new ReadPart(new RustNothing(), start, index, Nested: null));
            return;
        }

        Open(start, !opening.Groups["end"].Success, before);
    }

    private void Open(int start, bool isCapture, RustSyntaxFlags before)
    {
        outer.Push(group);
        group = new OpenGroup(start, index, isCapture, before);
    }

    /// <summary>Ends the group, when there is one.</summary>
    /// <param name="end">Where what it holds ends.</param>
    private void CloseGroup(int end)
    {
        if (outer.Count == 0)
        {
            unbalanced ??= new RegexFault("unopened group", end, 1);
            return;
        }

        // A group inside more than the limit and one more cannot be the part refused, nor change which it is: the groups around it are
        // too many without it. It is left out, so that a pattern nested very deep takes little time.
        if (outer.Count > RustPattern.NestingLimit + 1)
        {
            flags = group.FlagsBefore;
            group = outer.Pop();
            return;
        }

        ReadPart inner = group.Finish(end);
        RustNode node = group.IsCapture ? new RustCapture(inner.Node) : inner.Node;
        ReadPart closed = new(node, group.Start, index, new NestedPart(group.Start, index, [inner.Nested]));
        flags = group.FlagsBefore;
        group = outer.Pop();
        group.Add(closed);
    }

    private void Repeat()
    {
        if (!TryReadCount(out uint minimum, out uint? maximum))
        {
            index++;
            return;
        }

        index += index < pattern.Length && pattern[index] == '?' ? 1 : 0;
        group.RepeatLast(minimum, maximum, index);
    }

    private bool TryReadCount(out uint minimum, out uint? maximum)
    {
        char written = pattern[index];
        if (written == '{')
        {
            return TryReadBraces(out minimum, out maximum);
        }

        index++;
        minimum = written == '+' ? 1u : 0;
        maximum = written == '?' ? 1 : null;
        return true;
    }

    private bool TryReadBraces(out uint minimum, out uint? maximum)
    {
        minimum = 0;
        maximum = null;
        Match count = Count.Match(pattern, index);
        if (!count.Success)
        {
            return false;
        }

        index += count.Length;
        minimum = ToNumber(count.Groups["minimum"]);
        maximum = (count.Groups["comma"].Success, count.Groups["maximum"].Success) switch
        {
            (false, _) => minimum,
            (_, true) => ToNumber(count.Groups["maximum"]),
            _ => null,
        };
        return true;
    }

    private static uint ToNumber(Group digits) =>
        uint.TryParse(digits.ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out uint number) ? number : uint.MaxValue;

    private void ReadAtom()
    {
        int start = index;
        if (flags.IsExtended && SkipExtended())
        {
            return;
        }

        (RustNode node, NestedPart? nested) = pattern[index] == '[' ? classes.ReadClass(ref index, flags) : (ReadOne(), null);
        group.Add(new ReadPart(node, start, index, nested));
    }

    private RustNode ReadOne() => pattern[index] switch
    {
        '\\' => ReadEscape(),
        '.' => ReadDot(),
        '^' or '$' => ReadLineEdge(),
        _ => classes.ReadCharacter(ref index, flags),
    };

    /// <summary>Passes over white space or a comment, under <c>(?x)</c>.</summary>
    private bool SkipExtended()
    {
        if (pattern[index] == '#')
        {
            int end = pattern.IndexOf('\n', index);
            index = end < 0 ? pattern.Length : end + 1;
            return true;
        }

        bool isSpace = char.IsWhiteSpace(pattern[index]);
        index += isSpace ? 1 : 0;
        return isSpace;
    }

    private RustNode ReadEscape()
    {
        Match assertion = Assertion.Match(pattern, index);
        if (!assertion.Success)
        {
            return classes.ReadEscape(ref index, flags);
        }

        index += assertion.Length;
        return new RustAssertion(assertion.Value, IsMultiline: false);
    }

    private RustClass ReadDot()
    {
        index++;
        return (flags.IsUnicode, flags.IsDotAll) switch
        {
            (true, false) => AnyCharacterInLine,
            (true, true) => AnyCharacter,
            (_, false) => AnyByteInLine,
            _ => AnyByte,
        };
    }

    private RustAssertion ReadLineEdge() => new(pattern[index++].ToString(), flags.IsMultiline);

    /// <summary>A part that was read, and where it was.</summary>
    /// <param name="Node">The part.</param>
    /// <param name="Start">Where it starts.</param>
    /// <param name="End">Where it ends.</param>
    /// <param name="Nested">What counts against the limit on nesting; null when nothing does.</param>
    private readonly record struct ReadPart(RustNode Node, int Start, int End, NestedPart? Nested);

    /// <summary>A group whose end has not been read.</summary>
    /// <param name="Start">Where it starts.</param>
    /// <param name="ContentStart">Where what it holds starts.</param>
    /// <param name="IsCapture">Whether it captures.</param>
    /// <param name="FlagsBefore">The flags that hold again after it.</param>
    private sealed record OpenGroup(int Start, int ContentStart, bool IsCapture, RustSyntaxFlags FlagsBefore)
    {
        private readonly List<ReadPart> choices = [];
        private readonly List<ReadPart> row = [];

        public void Add(ReadPart part) => row.Add(part);

        public void RepeatLast(uint minimum, uint? maximum, int end)
        {
            if (row.Count > 0)
            {
                ReadPart last = row[^1];
                row[^1] = new ReadPart(RustNode.Repeat(last.Node, minimum, maximum), last.Start, end, new NestedPart(last.Start, end, [last.Nested]));
            }
        }

        public void EndChoice(int end)
        {
            choices.Add(Join(row, RustNode.Concatenate, row.Count == 0 ? end : row[0].Start, row.Count == 0 ? end : row[^1].End));
            row.Clear();
        }

        public ReadPart Finish(int end)
        {
            EndChoice(end);
            return Join(choices, RustNode.Alternate, ContentStart, end);
        }

        private static ReadPart Join(List<ReadPart> parts, Func<IEnumerable<RustNode>, RustNode> join, int start, int end) =>
            new(join(parts.Select(part => part.Node)), start, end, parts.Count < 2 ? parts.FirstOrDefault().Nested : new NestedPart(start, end, parts.Select(part => part.Nested)));
    }
}
