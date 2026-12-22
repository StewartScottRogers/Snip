namespace Snip.Miller.Formats.Abstractions;

/// <summary>What Go's limits need to know about one parsed piece of a regular expression.</summary>
/// <param name="Copies">The most copies nested <c>{n,m}</c> counts make of anything inside it; 0 when it has no such count.</param>
/// <param name="Height">How deep its syntax tree is. Go's own simplifications, such as merging nested alternations, are not modelled, so this can be a little more than Go's.</param>
/// <param name="Size">How many instructions its program takes.</param>
internal readonly record struct GoRegexPiece(long Copies, int Height, long Size)
{
    /// <summary>One character, class or assertion.</summary>
    public static readonly GoRegexPiece Single = new(0, 1, 1);

    /// <summary>Gets a value indicating whether Go lets nested counts make this many copies.</summary>
    public bool IsWithinCopyLimit => Copies <= 1000;

    /// <summary>Gets a value indicating whether Go lets a syntax tree be this deep.</summary>
    public bool IsWithinHeightLimit => Height <= 1000;

    /// <summary>Gets a value indicating whether Go lets a program be this large: 128 MiB of 40-byte instructions.</summary>
    public bool IsWithinSizeLimit => Size <= (128 << 20) / 40;

    /// <summary>Joins the pieces that follow one another in a sequence.</summary>
    /// <param name="pieces">The pieces.</param>
    /// <returns>The sequence.</returns>
    public static GoRegexPiece Sequence(IReadOnlyCollection<GoRegexPiece> pieces) => Join(pieces, 0);

    /// <summary>Joins the alternatives of a group.</summary>
    /// <param name="alternatives">The alternatives, at least one.</param>
    /// <returns>The alternation.</returns>
    public static GoRegexPiece Alternation(IReadOnlyCollection<GoRegexPiece> alternatives) => Join(alternatives, alternatives.Count - 1);

    /// <summary>Wraps this piece in a capturing group.</summary>
    /// <returns>The group.</returns>
    public GoRegexPiece Capture() => new(Copies, Height + 1, Size + 2);

    /// <summary>Repeats this piece with <c>*</c>, <c>+</c> or <c>?</c>.</summary>
    /// <param name="operation">The operator.</param>
    /// <returns>The repetition.</returns>
    public GoRegexPiece Repeat(char operation) => new(Copies, Height + 1, Size + (operation == '*' ? 2 : 1));

    /// <summary>Repeats this piece with a count.</summary>
    /// <param name="minimum">The least copies.</param>
    /// <param name="maximum">The most copies, or <see langword="null"/> for no limit.</param>
    /// <returns>The repetition.</returns>
    public GoRegexPiece Repeat(int minimum, int? maximum)
    {
        long copies = Math.Max(1, Copies);
        return maximum switch
        {
            0 => new(0, Height + 1, 1),
            null when minimum == 0 => new(Copies, Height + 1, Size + 2),
            null => new(minimum * copies, Height + 1, (minimum * Size) + 1),
            int most => new(most * copies, Height + 1, (most * Size) + most - minimum),
        };
    }

    private static GoRegexPiece Join(IReadOnlyCollection<GoRegexPiece> pieces, int extraSize) => pieces.Count switch
    {
        0 => Single,
        1 => pieces.First(),
        _ => JoinSeveral(pieces, extraSize),
    };

    private static GoRegexPiece JoinSeveral(IReadOnlyCollection<GoRegexPiece> pieces, int extraSize)
    {
        bool isLiteralText = pieces.All(piece => piece == Single);
        return new(
            pieces.Max(piece => piece.Copies),
            pieces.Max(piece => piece.Height) + (isLiteralText ? 0 : 1),
            pieces.Sum(piece => piece.Size) + extraSize);
    }
}
