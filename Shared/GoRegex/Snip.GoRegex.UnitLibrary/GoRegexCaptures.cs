namespace Snip.GoRegex;

/// <summary>
/// Where the groups on one way through a program start and end: the last position noted, and all those noted before it,
/// which ways that part later share instead of each having a copy.
/// </summary>
/// <remarks>
/// Every so many notes the positions are put in one array and the notes before are let go. So what a way holds stays in
/// proportion to the number of groups, however long the text, and noting a position takes the same time on average.
/// </remarks>
internal sealed class GoRegexCaptures
{
    private const int NoPosition = -1;
    private const int NotYetFound = -2;

    private readonly int _slot;
    private readonly int _position;
    private GoRegexCaptures? _before;
    private int[]? _gathered;

    private GoRegexCaptures(GoRegexCaptures? before, int slot, int position)
    {
        _before = before;
        _slot = slot;
        _position = position;
        ChainLength = before is null ? 0 : before.ChainLength + 1;
    }

    /// <summary>Gets the captures of a way that has noted no position.</summary>
    public static GoRegexCaptures None { get; } = new(null, 0, NoPosition);

    /// <summary>Gets how many notes are held one by one, not yet gathered in an array.</summary>
    public int ChainLength { get; private set; }

    /// <summary>Gives the longest chain of notes held one by one.</summary>
    /// <param name="slotCount">How many slots there are, two a group.</param>
    /// <returns>The length, which keeps the notes of a way about as large as an array of all its slots.</returns>
    public static int LongestChain(int slotCount) => 4 + (slotCount / 8);

    /// <summary>Notes a position on top of these, which stay as they are for the other ways that have them.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="position">The position.</param>
    /// <param name="slotCount">How many slots there are, two a group.</param>
    /// <returns>These captures with the position noted.</returns>
    public GoRegexCaptures With(int slot, int position, int slotCount)
    {
        if (ChainLength >= LongestChain(slotCount))
        {
            Gather(slotCount);
        }

        return new(this, slot, position);
    }

    /// <summary>Writes the position last noted in each slot, or -1 where there is none.</summary>
    /// <param name="slots">Where to write them.</param>
    public void CopyTo(Span<int> slots)
    {
        slots.Fill(NotYetFound);
        GoRegexCaptures note = this;
        for (; note._before is not null; note = note._before)
        {
            if (slots[note._slot] == NotYetFound)
            {
                slots[note._slot] = note._position;
            }
        }

        for (int slot = 0; slot < slots.Length; slot++)
        {
            if (slots[slot] == NotYetFound)
            {
                slots[slot] = note._gathered is null ? NoPosition : note._gathered[slot];
            }
        }
    }

    private void Gather(int slotCount)
    {
        int[] gathered = new int[slotCount];
        CopyTo(gathered);
        _gathered = gathered;
        _before = null;
        ChainLength = 0;
    }
}
