namespace Snip.Diff;

/// <summary>Writes the colours of one comparison; without a palette it writes nothing.</summary>
/// <param name="palette">The colours, or <see langword="null"/> for none.</param>
/// <param name="output">Where they go.</param>
internal sealed class DiffPaint(DiffPalette? palette, DiffByteOutput output)
{
    /// <summary>Starts a colour.</summary>
    /// <param name="colour">The colour.</param>
    public void Start(DiffColour colour)
    {
        if (palette is not null && colour != DiffColour.None)
        {
            output.Write(palette.Start(colour));
        }
    }

    /// <summary>Ends a colour that was started.</summary>
    /// <param name="colour">The colour.</param>
    public void End(DiffColour colour)
    {
        if (palette is not null && colour != DiffColour.None)
        {
            output.Write(palette.End());
        }
    }

    /// <summary>Writes diff's own words in a colour.</summary>
    /// <param name="colour">The colour.</param>
    /// <param name="words">The words, without a newline.</param>
    public void Write(DiffColour colour, string words)
    {
        Start(colour);
        output.Write(words);
        End(colour);
    }
}

/// <summary>
/// A run's colouring. As in the pinned diff, a palette it cannot read is complained of when the first difference is about to be
/// written, which is then not coloured; those after it are, with what was read of the palette.
/// </summary>
internal sealed class DiffColouring
{
    private readonly DiffPalette? palette;
    private string? complaint;

    /// <summary>Initializes a new instance of the <see cref="DiffColouring"/> class.</summary>
    /// <param name="coloured">Whether the run is coloured.</param>
    /// <param name="text">The palette of <c>--palette</c>.</param>
    public DiffColouring(bool coloured, string? text)
    {
        if (coloured)
        {
            (palette, complaint) = DiffPalette.Read(text);
        }
    }

    /// <summary>The paint of the next difference.</summary>
    /// <param name="output">Where it is written.</param>
    /// <param name="warn">Says what is wrong with the palette.</param>
    /// <returns>The paint.</returns>
    public DiffPaint Next(DiffByteOutput output, Action<string> warn)
    {
        if (complaint is null)
        {
            return new DiffPaint(palette, output);
        }

        warn(complaint);
        complaint = null;
        return new DiffPaint(null, output);
    }
}
