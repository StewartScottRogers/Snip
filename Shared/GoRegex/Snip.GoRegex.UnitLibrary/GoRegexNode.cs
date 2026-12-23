namespace Snip.GoRegex;

/// <summary>
/// One parsed piece of a Go pattern, simplified as Go's <c>regexp/syntax</c> does where that changes what the groups
/// capture, with what Go's limits need to know of the piece as it was written.
/// </summary>
internal sealed class GoRegexNode
{
    /// <summary><see cref="Maximum"/> when there is no limit.</summary>
    public const int Unbounded = -1;

    private const int MostCopies = 1000;
    private const int MostHeight = 1000;

    // Go's maxSize: 128 MiB of 40-byte instructions.
    private const long MostInstructions = (128 << 20) / 40;

    private long _copies = 1;
    private int _height = 1;
    private long _size = 1;

    private GoRegexNode(GoRegexNodeKind kind) => Kind = kind;

    /// <summary>Gets the empty string's node.</summary>
    public static GoRegexNode Empty { get; } = new(GoRegexNodeKind.Empty);

    /// <summary>Gets what the node matches.</summary>
    public GoRegexNodeKind Kind { get; }

    /// <summary>Gets the pieces inside it.</summary>
    public IReadOnlyList<GoRegexNode> Children { get; private init; } = [];

    /// <summary>Gets a class's code points.</summary>
    public GoRegexRuneSet Set { get; private init; } = GoRegexRuneSet.Empty;

    /// <summary>Gets an assertion's kind.</summary>
    public GoRegexAssertion Assertion { get; private init; }

    /// <summary>Gets a capture's number, from 1.</summary>
    public int CaptureNumber { get; private init; }

    /// <summary>Gets a repetition's least count.</summary>
    public int Minimum { get; private init; }

    /// <summary>Gets a repetition's greatest count, or <see cref="Unbounded"/>.</summary>
    public int Maximum { get; private init; }

    /// <summary>Gets a value indicating whether a repetition prefers more copies to fewer.</summary>
    public bool Greedy { get; private init; }

    /// <summary>Gets a value indicating whether the counts nested here stay within Go's 1000 copies (<c>repeatIsValid</c>).</summary>
    public bool IsWithinCopyLimit => _copies <= MostCopies;

    /// <summary>Gets a value indicating whether its program stays within Go's size limit.</summary>
    public bool IsWithinSizeLimit => _size <= MostInstructions;

    /// <summary>Gets a value indicating whether it nests no deeper than Go lets it.</summary>
    public bool IsWithinHeightLimit => _height <= MostHeight;

    // Go keeps a run of literals as one node.
    private bool IsText { get; init; }

    private bool IsUnary => Maximum == Unbounded ? Minimum <= 1 : Minimum == 0 && Maximum == 1;

    /// <summary>Makes a class.</summary>
    /// <param name="set">Its code points.</param>
    /// <returns>The node.</returns>
    public static GoRegexNode Class(GoRegexRuneSet set) => new(GoRegexNodeKind.Class) { Set = set, IsText = set.IsSingle };

    /// <summary>Makes an assertion.</summary>
    /// <param name="assertion">Its kind.</param>
    /// <returns>The node.</returns>
    public static GoRegexNode Assert(GoRegexAssertion assertion) => new(GoRegexNodeKind.Assertion) { Assertion = assertion };

    /// <summary>Makes a capturing group.</summary>
    /// <param name="child">What it holds.</param>
    /// <param name="number">Its number, from 1.</param>
    /// <returns>The node.</returns>
    public static GoRegexNode Capture(GoRegexNode child, int number) =>
        new(GoRegexNodeKind.Capture) { Children = [child], CaptureNumber = number, _copies = child._copies, _height = child._height + 1, _size = child._size + 2 };

    /// <summary>Makes a sequence.</summary>
    /// <param name="pieces">The pieces, in order.</param>
    /// <returns>The node: the piece itself when there is only one.</returns>
    public static GoRegexNode Concatenate(IReadOnlyList<GoRegexNode> pieces) => Join(GoRegexNodeKind.Concatenation, pieces);

    /// <summary>Makes a choice.</summary>
    /// <param name="alternatives">The alternatives, first choice first.</param>
    /// <returns>The node: the alternative itself when there is only one, or one class when each is a class.</returns>
    public static GoRegexNode Alternate(IReadOnlyList<GoRegexNode> alternatives) =>
        alternatives.All(alternative => alternative.Kind == GoRegexNodeKind.Class)
            ? Class(GoRegexRuneSet.Of(alternatives.SelectMany(alternative => alternative.Set.Ranges)))
            : Join(GoRegexNodeKind.Alternation, alternatives);

    /// <summary>Makes a repetition.</summary>
    /// <param name="child">The piece repeated.</param>
    /// <param name="minimum">The least copies.</param>
    /// <param name="maximum">The most copies, or <see cref="Unbounded"/>.</param>
    /// <param name="greedy">Whether more copies are preferred.</param>
    /// <returns>The node.</returns>
    public static GoRegexNode Repeat(GoRegexNode child, int minimum, int maximum, bool greedy) =>
        new(GoRegexNodeKind.Repetition)
        {
            Children = [child],
            Minimum = minimum,
            Maximum = maximum,
            Greedy = greedy,
            _copies = maximum == 0 ? 0 : Math.Max(1, Math.Max(minimum, maximum)) * Math.Max(1, child._copies),
            _height = child._height + 1,
            _size = Math.Max(1, SizeOf(child._size, minimum, maximum)),
        };

    /// <summary>Simplifies a repetition as Go's <c>Simplify</c> does: <c>(?:a*)*</c> is <c>a*</c>, <c>a{1}</c> is <c>a</c> and <c>a{0}</c> is empty.</summary>
    /// <returns>The simpler node, or this one when it is not a repetition.</returns>
    public GoRegexNode Simplify()
    {
        Stack<GoRegexNode> repetitions = new();
        GoRegexNode simple = this;
        while (simple.Kind == GoRegexNodeKind.Repetition)
        {
            repetitions.Push(simple);
            simple = simple.Children[0];
        }

        while (repetitions.TryPop(out GoRegexNode? repetition))
        {
            simple = repetition.Around(simple);
        }

        return simple;
    }

    private GoRegexNode Around(GoRegexNode child)
    {
        if (Maximum == 0 || child.Kind == GoRegexNodeKind.Empty)
        {
            return Empty;
        }

        return IsRedundantAround(child) ? child : Repeat(child, Minimum, Maximum, Greedy);
    }

    private bool IsRedundantAround(GoRegexNode child) =>
        Repeats(1, 1)
        || (IsUnary && child.Kind == GoRegexNodeKind.Repetition && child.Greedy == Greedy && child.Repeats(Minimum, Maximum));

    private bool Repeats(int minimum, int maximum) => Minimum == minimum && Maximum == maximum;

    // Go's calcSize for x*, xxx+ and xx(x(x)?)?.
    private static long SizeOf(long size, int minimum, int maximum)
    {
        if (maximum == Unbounded)
        {
            return minimum == 0 ? size + 2 : (minimum * size) + 1;
        }

        return (maximum * size) + maximum - minimum;
    }

    private static GoRegexNode Join(GoRegexNodeKind kind, IReadOnlyList<GoRegexNode> pieces) => pieces.Count switch
    {
        0 => Empty,
        1 => pieces[0],
        _ => JoinSeveral(kind, pieces),
    };

    // Go's collapse: a sequence directly in a sequence, or a choice directly in a choice, joins it.
    private static GoRegexNode JoinSeveral(GoRegexNodeKind kind, IReadOnlyList<GoRegexNode> pieces)
    {
        bool isText = kind == GoRegexNodeKind.Concatenation && pieces.All(piece => piece.IsText);
        return new(kind)
        {
            Children = [.. pieces.SelectMany(piece => piece.Kind == kind ? piece.Children : [piece])],
            IsText = isText,
            _copies = pieces.Max(piece => piece._copies),
            _height = isText ? 1 : HeightOver(kind, pieces),
            _size = SizeOver(kind, pieces),
        };
    }

    private static int HeightOver(GoRegexNodeKind kind, IReadOnlyList<GoRegexNode> pieces) =>
        1 + pieces.Max(piece => piece.Kind == kind && !piece.IsText ? piece._height - 1 : piece._height);

    // Go needs one instruction more to choose between two alternatives.
    private static long SizeOver(GoRegexNodeKind kind, IReadOnlyList<GoRegexNode> pieces) =>
        pieces.Sum(piece => piece._size) + (kind == GoRegexNodeKind.Alternation ? pieces.Count - 1 : 0);
}
