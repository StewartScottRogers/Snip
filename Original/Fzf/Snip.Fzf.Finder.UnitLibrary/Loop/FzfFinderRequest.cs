using Snip.Fzf.Options;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Process.Templates;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Everything <see cref="FzfFinder"/> works on.</summary>
/// <param name="Options">The parsed options.</param>
/// <param name="Terminal">The terminal keys are read from and the screen is drawn on.</param>
/// <param name="Candidates">Where the candidates come from.</param>
/// <param name="Output">Standard output, which the selection is written to once the terminal is restored; open it with <see cref="FzfStandardStreams"/>, not <see cref="Console"/>.</param>
public sealed record FzfFinderRequest(FzfOptions Options, IFzfTerminal Terminal, IFzfCandidateSource Candidates, Stream Output)
{
    /// <summary>Gets standard error, which <c>become</c> writes to when its shell cannot be started.</summary>
    public Stream ErrorOutput { get; init; } = FzfStandardStreams.OpenError();

    /// <summary>Gets the clock every timer runs on.</summary>
    public TimeProvider TimeProvider { get; init; } = TimeProvider.System;

    /// <summary>Gets what gives an environment variable's value, or <see langword="null"/> when it is unset.</summary>
    public Func<string, string?> ReadEnvironmentVariable { get; init; } = Environment.GetEnvironmentVariable;

    /// <summary>Gets a value indicating whether Windows' rules apply: its key names, default borders and shell.</summary>
    public bool IsWindows { get; init; } = OperatingSystem.IsWindows();

    /// <summary>Gets what runs child processes for the actions that need one.</summary>
    public IFzfProcessRunner ProcessRunner { get; init; } = new FzfGatedProcesses(new SystemProcessRunner());

    /// <summary>Gets where the files of the placeholders' <c>f</c> flag are written.</summary>
    public IFzfTemporaryFileStore TemporaryFiles { get; init; } = new FzfGatedTemporaryFiles(new SystemTemporaryFileStore());

    /// <summary>Gets the scheduler searches run on.</summary>
    public TaskScheduler SearchScheduler { get; init; } = TaskScheduler.Default;

    /// <summary>Gets the parts attached to the finder: those this library names with <see cref="FzfFinderPartAttribute{TPart}"/>.</summary>
    internal IReadOnlyList<FzfFinderPart> Parts { get; init; } = FzfFinderPartAttribute.CreateParts(typeof(FzfFinderRequest).Assembly);
}
