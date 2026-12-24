namespace Snip.Miller.Records;

/// <summary>
/// How one run writes its floats: mlr 6.24.0's <c>--ofmt</c>, which mlr keeps in a global variable of its process. Here it belongs to the
/// run that started it and to the threads and tasks that run starts, so runs side by side in one process do not see each other's (ADR-0341).
/// </summary>
public sealed class MillerFloatOutputFormat : IDisposable
{
    private static readonly AsyncLocal<MillerFloatOutputFormat?> Current = new();

    private readonly MillerFloatOutputFormat? previous;

    private MillerFloatOutputFormat(MillerFloatOutputFormat? previous)
    {
        this.previous = previous;
    }

    /// <summary>
    /// Gets or sets what gives a float its text, in <see cref="MillerValue.OutputText"/> and so everywhere mlr's <c>String()</c> does;
    /// <see langword="null"/>, as at the start, leaves each float the text it has.
    /// </summary>
    public Func<double, string>? FormatFloat { get; set; }

    /// <summary>Gets what gives a float its text here, or <see langword="null"/> when nothing does.</summary>
    internal static Func<double, string>? CurrentFormatFloat => Current.Value?.FormatFloat;

    /// <summary>Starts a run whose floats are not formatted, whatever the caller's own run does, until the result is disposed.</summary>
    /// <returns>The run's format.</returns>
    public static MillerFloatOutputFormat StartRun()
    {
        MillerFloatOutputFormat format = new(Current.Value);
        Current.Value = format;
        return format;
    }

    /// <summary>Ends the run: the caller's own format, if it has one, counts again.</summary>
    public void Dispose() => Current.Value = this.previous;
}
