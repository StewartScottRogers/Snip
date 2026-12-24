namespace Snip.Miller.Records;

/// <summary>
/// Whether one run's error values carry the reason mlr 6.24.0 gives for them, which only its <c>-x</c> prints. mlr words every reason;
/// here a run without <c>-x</c> makes none, so its errors cost nothing and hold on to no text (ADR-0374). The setting belongs to the run
/// that started it and to the threads and tasks that run starts, as <see cref="MillerFloatOutputFormat"/> does.
/// </summary>
public sealed class MillerErrorReasons : IDisposable
{
    private static readonly AsyncLocal<MillerErrorReasons?> Current = new();

    private readonly MillerErrorReasons? previous;

    private MillerErrorReasons(MillerErrorReasons? previous)
    {
        this.previous = previous;
    }

    /// <summary>Gets or sets a value indicating whether <see cref="MillerError"/> gives the errors it makes their reasons; not so at the start.</summary>
    public bool AreKept { get; set; }

    /// <summary>Gets a value indicating whether the run this is called from keeps the reasons.</summary>
    internal static bool AreKeptHere => Current.Value is { AreKept: true };

    /// <summary>Starts a run that keeps no reasons, whatever the caller's own run does, until the result is disposed.</summary>
    /// <returns>The run's setting.</returns>
    public static MillerErrorReasons StartRun()
    {
        MillerErrorReasons reasons = new(Current.Value);
        Current.Value = reasons;
        return reasons;
    }

    /// <summary>Ends the run: the caller's own setting, if it has one, counts again.</summary>
    public void Dispose() => Current.Value = this.previous;
}
