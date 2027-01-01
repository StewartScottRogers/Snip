
namespace Snip.TerminalDevices.Unix;

/// <summary><c>/dev/tty</c>, its mode set by <c>stty</c> (ADR-0161).</summary>
internal sealed class UnixTerminalDevice : ITerminalDevice
{
    private readonly IStty stty;
    private readonly Func<Action, IDisposable> watchSize;
    private readonly string savedSettings;
    private readonly ITtyStream tty;

    /// <summary>Saves the terminal's settings and opens it.</summary>
    /// <param name="stty">Runs <c>stty</c> on the terminal.</param>
    /// <param name="openTty">Opens the terminal's bytes.</param>
    /// <param name="watchSize">Calls its argument on each window size signal, until the result is disposed.</param>
    /// <exception cref="IOException">There is no terminal.</exception>
    public UnixTerminalDevice(IStty stty, Func<ITtyStream> openTty, Func<Action, IDisposable> watchSize)
    {
        this.stty = stty;
        this.watchSize = watchSize;
        savedSettings = RunOrThrow(SttyArguments.Save).Trim();
        tty = openTty();
    }

    /// <inheritdoc/>
    public void EnterRawMode() => RunOrThrow(SttyArguments.Raw);

    /// <inheritdoc/>
    public void RestoreMode() => stty.Run(savedSettings);

    /// <inheritdoc/>
    public TerminalDeviceSize? ReadSize() =>
        SttyArguments.ParseSize(stty.Run(SttyArguments.Size).Output) is TerminalDeviceSize size ? size with { PixelHeight = tty.ReadPixelHeight() } : null;

    /// <inheritdoc/>
    public byte[] Read(TimeSpan timeout)
    {
        if (!tty.WaitReadable(timeout))
        {
            return [];
        }

        byte[] buffer = new byte[1024];
        int length = tty.Read(buffer);
        return length > 0 ? buffer[..length] : throw new EndOfStreamException("The terminal has hung up.");
    }

    /// <inheritdoc/>
    public void Write(ReadOnlySpan<byte> bytes) => tty.Write(bytes);

    /// <inheritdoc/>
    public IDisposable WatchSize(Action sizeMayHaveChanged) => watchSize(sizeMayHaveChanged);

    /// <inheritdoc/>
    public void Dispose() => tty.Dispose();

    private string RunOrThrow(IReadOnlyList<string> arguments)
    {
        SttyResult result = stty.Run(arguments);
        return result.ExitCode == 0
            ? result.Output
            : throw new IOException($"stty {arguments[0]} exited with {result.ExitCode}: {result.Error.Trim()}");
    }
}
