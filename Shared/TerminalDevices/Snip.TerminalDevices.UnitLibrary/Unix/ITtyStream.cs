namespace Snip.TerminalDevices.Unix;

/// <summary>The bytes of an open <c>/dev/tty</c>.</summary>
internal interface ITtyStream : IDisposable
{
    /// <summary>Waits up to <paramref name="timeout"/> until a read would not block, and returns whether it would not.</summary>
    bool WaitReadable(TimeSpan timeout);

    /// <summary>Reads what has arrived; 0 when the terminal has hung up.</summary>
    int Read(Span<byte> buffer);

    /// <summary>The height in pixels the terminal reports, or 0 when it gives none.</summary>
    int ReadPixelHeight();

    /// <summary>Writes the bytes.</summary>
    void Write(ReadOnlySpan<byte> bytes);
}
