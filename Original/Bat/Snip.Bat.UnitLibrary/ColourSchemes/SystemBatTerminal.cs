using System.Diagnostics.CodeAnalysis;
using Snip.TerminalDevices;

namespace Snip.Bat.ColourSchemes;

/// <summary>The process's real terminal.</summary>
[ExcludeFromCodeCoverage(Justification = "Only connects the real terminal, which tests have none of; TerminalColourSchemeDetectorTests use a fake.")]
internal sealed class SystemBatTerminal : IBatTerminal
{
    /// <inheritdoc/>
    public bool HasStandardStream => !(Console.IsInputRedirected && Console.IsOutputRedirected && Console.IsErrorRedirected);

    /// <inheritdoc/>
    public ITerminalDevice Open() => SystemTerminalDevice.Open();

    /// <inheritdoc/>
    public IDisposable WatchExit(Action beforeExit) => ProcessExitWatch.Start(beforeExit, () => false);

    /// <inheritdoc/>
    public int? CountUnread() => OperatingSystem.IsWindows() ? null : UnixTerminalInput.CountUnread();

    /// <inheritdoc/>
    public void Pause(TimeSpan time)
    {
        using ManualResetEventSlim neverSet = new();
        neverSet.Wait(time);
    }

    /// <inheritdoc/>
    public void TypeAgain(byte[] typed)
    {
        if (OperatingSystem.IsWindows())
        {
            WindowsConsoleInput.Type(WindowsTypedKeys.Characters(typed));
        }
        else
        {
            UnixTerminalInput.Type(typed);
        }
    }
}
