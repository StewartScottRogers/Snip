using System.Diagnostics.CodeAnalysis;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Source.Walking;
using Snip.Fzf.Terminal.Platform;

namespace Snip.Fzf;

/// <summary>
/// What <see cref="FzfFinderMode"/> uses of the process it runs in: this process's by default. The finder reads and writes the
/// standard streams themselves, not the invocation's, because candidates are bytes and .NET's <see cref="Console"/> writes to the
/// terminal (ADR-0180).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Names the real terminal, streams, shell and disk; FzfFinderModeTests replace each.")]
internal sealed record FzfFinderHost
{
    /// <summary>Gets what opens the controlling terminal.</summary>
    public Func<FzfTerminalOpening> OpenTerminal { get; init; } = FzfTerminalFactory.Open;

    /// <summary>Gets what tells whether standard input is a terminal.</summary>
    public Func<bool> IsInputTerminal { get; init; } = () => !Console.IsInputRedirected;

    /// <summary>Gets what opens standard input.</summary>
    public Func<Stream> OpenInput { get; init; } = Console.OpenStandardInput;

    /// <summary>Gets what opens standard output.</summary>
    public Func<Stream> OpenOutput { get; init; } = FzfStandardStreams.OpenOutput;

    /// <summary>Gets what opens standard error.</summary>
    public Func<Stream> OpenError { get; init; } = FzfStandardStreams.OpenError;

    /// <summary>Gets what reads an environment variable.</summary>
    public Func<string, string?> ReadEnvironmentVariable { get; init; } = Environment.GetEnvironmentVariable;

    /// <summary>Gets a value indicating whether Windows' rules apply.</summary>
    public bool IsWindows { get; init; } = OperatingSystem.IsWindows();

    /// <summary>Gets what runs child processes.</summary>
    public IFzfProcessRunner ProcessRunner { get; init; } = new SystemProcessRunner();

    /// <summary>Gets what gives the disk the walker lists.</summary>
    public Func<FzfWalkerSystem> OpenWalkerSystem { get; init; } = () => FzfWalkerSystem.ForThisProcess(Environment.GetEnvironmentVariable);

    /// <summary>Gets the clock.</summary>
    public TimeProvider TimeProvider { get; init; } = TimeProvider.System;
}
