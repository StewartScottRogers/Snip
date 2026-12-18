namespace Snip.Csvkit.Csvsql.UnitTests;

/// <summary>An <see cref="IConnectionRunner"/> that keeps the run it was given and returns 0.</summary>
internal sealed class RecordingConnectionRunner : IConnectionRunner
{
    /// <summary>Gets the run, or <see langword="null"/> when the runner was not called.</summary>
    internal CsvsqlConnectionRun? Run { get; private set; }

    int IConnectionRunner.Run(CsvsqlConnectionRun run)
    {
        Run = run;
        return 0;
    }
}
