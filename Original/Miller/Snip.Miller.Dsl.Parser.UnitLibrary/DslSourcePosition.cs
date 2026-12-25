namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// Turns offsets into a program into the line and column Miller's lexer gives a token: lines from 1,
/// broken only at <c>\n</c>; columns from 1, counted in UTF-8 bytes. Offsets are asked for in order,
/// so each character is counted once.
/// </summary>
/// <param name="program">The DSL program.</param>
internal sealed class DslSourcePosition(string program)
{
    private int counted;
    private int line = 1;
    private int column = 1;

    /// <summary>Gives the line and column of the character at <paramref name="offset"/>.</summary>
    /// <param name="offset">The offset, no less than any offset asked for before.</param>
    /// <returns>The line and the column.</returns>
    public (int Line, int Column) At(int offset)
    {
        for (; counted < offset; counted++)
        {
            char character = program[counted];
            if (character == '\n')
            {
                line++;
                column = 1;
            }
            else
            {
                column += Utf8Length(character, counted > 0 && char.IsHighSurrogate(program[counted - 1]));
            }
        }

        return (line, column);
    }

    /// <summary>The UTF-8 bytes of one UTF-16 unit: a surrogate pair's four bytes are counted at its high half, and a low half alone holds one byte.</summary>
    private static int Utf8Length(char character, bool followsHighHalf) => character switch
    {
        < '\u0080' => 1,
        < '\u0800' => 2,
        _ when char.IsHighSurrogate(character) => 4,
        _ when char.IsLowSurrogate(character) => followsHighHalf ? 0 : 1,
        _ => 3,
    };
}
