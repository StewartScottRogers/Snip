namespace Snip.Fd.Output;

/// <summary>An entry to colour with every answer given; a file of mode 644 with one hard link unless said otherwise.</summary>
internal sealed class ColouredEntry(string? name, FdFileKind kind = FdFileKind.File) : IFdColouredEntry
{
    /// <summary>How many times a member that may read the disk was asked for.</summary>
    public int Reads { get; private set; }

    public string? Name => name;

    public FdFileKind Kind => kind;

    public int Mode
    {
        get
        {
            Reads++;
            return field;
        }

        init;
    } = 0x1A4;

    public long HardLinkCount
    {
        get
        {
            Reads++;
            return field;
        }

        init;
    } = 1;

    public bool LinkLeadsSomewhere
    {
        get
        {
            Reads++;
            return field;
        }

        init;
    } = true;
}
