namespace Snip.Miller.Records;

/// <summary>
/// The colours one run writes wherever it does not write the records that end its chain: in the JSON text of maps and arrays, and in what
/// <c>tee</c>, <c>split</c> and redirects write. mlr 6.24.0 colours those only with <c>-C</c> or <c>MLR_ALWAYS_COLOR</c>, also at a terminal.
/// Here they belong to the run that started them and to the threads and tasks that run starts, so runs side by side in one process do not
/// see each other's (ADR-0349).
/// </summary>
public sealed class MillerRunColours : IDisposable
{
    private static readonly AsyncLocal<MillerRunColours?> Running = new();

    private readonly MillerRunColours? previous;

    private MillerRunColours(MillerRunColours? previous)
    {
        this.previous = previous;
    }

    /// <summary>Gets the colours in force here, or <see langword="null"/> when text is written without.</summary>
    public static MillerTextColours? Current => Running.Value?.Colours;

    /// <summary>Gets or sets the run's colours; <see langword="null"/>, as at the start, writes text without.</summary>
    public MillerTextColours? Colours { get; set; }

    /// <summary>Starts a run without colours, whatever the caller's own run does, until the result is disposed.</summary>
    /// <returns>The run's colours.</returns>
    public static MillerRunColours StartRun()
    {
        MillerRunColours colours = new(Running.Value);
        Running.Value = colours;
        return colours;
    }

    /// <summary>Ends the run: the caller's own colours, if it has any, count again.</summary>
    public void Dispose() => Running.Value = this.previous;
}
