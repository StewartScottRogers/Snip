namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>
/// A child process's standard output, read as the bytes to search, as ripgrep's <c>CommandReader</c> reads it. At the end of
/// the output the process is waited for, and a failing exit throws <see cref="ChildProcessFailedException"/> with its standard
/// error. <see cref="Finish"/> ends a search that stopped early: the failure then counts only when the process wrote to standard error.
/// </summary>
/// <param name="process">The running process; disposed with the stream.</param>
/// <param name="failurePrefix">What comes before the standard error in the message when the failure is found at the end of the output.</param>
public sealed class ChildProcessInput(IChildProcess process, string failurePrefix) : Stream
{
    private bool reachedEnd;
    private bool closed;

    /// <inheritdoc />
    public override bool CanRead => true;

    /// <inheritdoc />
    public override bool CanSeek => false;

    /// <inheritdoc />
    public override bool CanWrite => false;

    /// <inheritdoc />
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc />
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <inheritdoc />
    public override int Read(Span<byte> buffer)
    {
        if (closed || buffer.IsEmpty)
        {
            return 0;
        }

        int read = process.StandardOutput.Read(buffer);
        if (read == 0)
        {
            reachedEnd = true;
            WaitForExitAndCheck(failurePrefix);
        }

        return read;
    }

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    /// <summary>Waits for the process after the search, as ripgrep closes its reader; does nothing once the end of the output was read.</summary>
    /// <exception cref="ChildProcessFailedException">The process failed and wrote to standard error.</exception>
    public void Finish() => WaitForExitAndCheck(string.Empty);

    /// <inheritdoc />
    public override void Flush()
    {
    }

    /// <inheritdoc />
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            process.Dispose();
        }

        base.Dispose(disposing);
    }

    private void WaitForExitAndCheck(string prefix)
    {
        if (closed)
        {
            return;
        }

        closed = true;
        if (process.CloseOutputAndWaitForExit() == 0)
        {
            return;
        }

        byte[] standardError = process.ReadStandardError();
        if (reachedEnd || standardError.Length > 0)
        {
            throw new ChildProcessFailedException(prefix + CommandErrorText.Format(standardError));
        }
    }
}
