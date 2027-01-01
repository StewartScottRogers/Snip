namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>Holds at one kind of place in a text, such as the start of a line.</summary>
/// <param name="kind">Which.</param>
/// <param name="flags">The settings where it stands.</param>
internal sealed class Pcre2PositionInstruction(Pcre2PositionKind kind, Pcre2Flags flags) : Pcre2Instruction
{
    private readonly CharacterClass word = Pcre2Characters.Named("word", flags.IsUnicodeClass(Pcre2AsciiClasses.Word))!;

    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine) => kind switch
    {
        Pcre2PositionKind.Circumflex => IsLineStart(machine),
        Pcre2PositionKind.Dollar => IsLineEnd(machine, flags.IsMultiline),
        Pcre2PositionKind.TextStart => machine.Position == machine.TextStart,
        Pcre2PositionKind.TextEndOrLastLineEnd => IsLineEnd(machine, isMultiline: false),
        _ => RunOther(machine),
    };

    private bool RunOther(Pcre2Machine machine) => kind switch
    {
        Pcre2PositionKind.TextEnd => machine.Position == machine.End,
        Pcre2PositionKind.SearchStart => machine.Position == machine.SearchStart,
        Pcre2PositionKind.WordBoundary => IsWordAfter(machine) != IsWordBefore(machine),
        Pcre2PositionKind.NoWordBoundary => IsWordAfter(machine) == IsWordBefore(machine),
        Pcre2PositionKind.MatchStart => machine.StartMatchHere(),
        _ => false,
    };

    private bool IsWordBefore(Pcre2Machine machine) =>
        machine.Position > machine.TextStart && machine.Holds(word, machine.CodePointAt(machine.Previous(machine.Position), out _));

    private bool IsWordAfter(Pcre2Machine machine) => machine.TryRead(out int codePoint, out _) && machine.Holds(word, codePoint);

    /// <summary>The start of a line, which the end of a text after its last line end is not.</summary>
    private bool IsLineStart(Pcre2Machine machine)
    {
        int position = machine.Position;
        if (position == machine.TextStart || !flags.IsMultiline)
        {
            return position == machine.TextStart;
        }

        return position < machine.End && FollowsLineEnd(machine, position);
    }

    private bool FollowsLineEnd(Pcre2Machine machine, int position) => machine.CharacterAt(position - 1) switch
    {
        '\n' => true,
        '\r' => flags.EndsLinesWithCarriageReturn && machine.CharacterAt(position) != '\n',
        _ => false,
    };

    private bool IsLineEnd(Pcre2Machine machine, bool isMultiline)
    {
        int left = machine.End - machine.Position;
        if (left == 0)
        {
            return true;
        }

        return EndsLine(machine.CharacterAt(machine.Position)) && (isMultiline || IsAllLeft(machine, left));
    }

    private bool EndsLine(char next) => next == '\n' || (flags.EndsLinesWithCarriageReturn && next == '\r');

    // Whether the line end that is next is the last of the text.
    private bool IsAllLeft(Pcre2Machine machine, int left) => left == 1 || (flags.EndsLinesWithCarriageReturn && left == 2 && machine.IsAt(machine.Position, "\r\n"));
}
