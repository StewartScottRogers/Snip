namespace Snip.Mcp;

/// <summary>
/// Tells from the processor time a worker has used when its command waits for something outside the process, such as a pipe that
/// nothing writes to, and has waited too long (ADR-0459). A command that works uses more. It also tells when a call has not
/// ended after <see cref="LongestCallInHours"/>, whatever its worker is doing (ADR-0580).
/// </summary>
internal sealed class CallWait
{
    /// <summary>How long a call may wait. Many clients give up on a call after 60 seconds.</summary>
    internal const int LimitInSeconds = 30;

    /// <summary>How long a call may take, working or not.</summary>
    internal const int LongestCallInHours = 2;

    /// <summary>How often <see cref="HasLastedTooLong"/> is to be asked.</summary>
    internal static readonly TimeSpan SamplePeriod = TimeSpan.FromSeconds(SecondsBetweenSamples);

    /// <summary>The processor time that shows that a command works. A worker that waits uses less in the whole limit.</summary>
    internal static readonly TimeSpan LeastWork = TimeSpan.FromMilliseconds(50);

    private const int SecondsBetweenSamples = 5;

    // Samples are counted, not time, so that a computer that slept does not end the calls it had in progress.
    private const int MostSamplesWithoutWork = LimitInSeconds / SecondsBetweenSamples;

    private const int MostSamples = LongestCallInHours * 60 * 60 / SecondsBetweenSamples;

    private TimeSpan _timeAtLastWork;
    private int _samplesWithoutWork;
    private int _samples;

    /// <summary>Gets whether the samples taken come to <see cref="LongestCallInHours"/>.</summary>
    public bool HasRunTooLong => _samples >= MostSamples;

    /// <summary>Takes one sample.</summary>
    /// <param name="processorTime">The processor time the worker has used since its start.</param>
    /// <returns>Whether the command has done next to nothing for <see cref="LimitInSeconds"/>.</returns>
    public bool HasLastedTooLong(TimeSpan processorTime)
    {
        _samples++;
        if (processorTime - _timeAtLastWork >= LeastWork)
        {
            _timeAtLastWork = processorTime;
            _samplesWithoutWork = 0;
            return false;
        }

        _samplesWithoutWork++;
        return _samplesWithoutWork >= MostSamplesWithoutWork;
    }
}
