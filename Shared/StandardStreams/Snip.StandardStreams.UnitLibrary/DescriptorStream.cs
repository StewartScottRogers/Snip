namespace Snip.StandardStreams;

/// <summary>An unbuffered stream over an open standard descriptor, in one direction; disposing it does not close the descriptor.</summary>
/// <param name="descriptor">The descriptor.</param>
/// <param name="access">The one direction it is used in: <see cref="FileAccess.Read"/> or <see cref="FileAccess.Write"/>.</param>
/// <param name="reportsGoneReader">
/// Whether a write that fails throws: <see cref="OutputReaderGoneException"/> once the program reading the pipe has gone, and
/// <see cref="OutputWriteFailedException"/> for any other reason, such as a full disk. Otherwise what was not written is dropped.
/// </param>
internal sealed class DescriptorStream(IStandardDescriptor descriptor, FileAccess access, bool reportsGoneReader = false) : Stream
{
    /// <inheritdoc/>
    public override bool CanRead => access == FileAccess.Read;

    /// <inheritdoc/>
    public override bool CanSeek => false;

    /// <inheritdoc/>
    public override bool CanWrite => access == FileAccess.Write;

    /// <inheritdoc/>
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <summary>Finds the name of the Windows pipe the stream writes to or reads from.</summary>
    /// <returns>The name, or <see langword="null"/> when there is none.</returns>
    public string? FindPipeName() => descriptor.FindPipeName();

    /// <inheritdoc/>
    public override int Read(Span<byte> buffer)
    {
        ThrowUnless(CanRead);
        if (buffer.IsEmpty)
        {
            return 0;
        }

        int? count;
        do
        {
            count = descriptor.Read(buffer);
        }
        while (count is null);

        return count.Value;
    }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    /// <inheritdoc/>
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        ThrowUnless(CanWrite);
        try
        {
            while (!buffer.IsEmpty)
            {
                buffer = buffer[descriptor.Write(buffer)..];
            }
        }
        catch (IOException) when (!reportsGoneReader)
        {
            // Nobody is left to read the rest, or standard error cannot take it: there is nowhere to say so (ADR-0598).
        }
        catch (IOException failure) when (failure is not OutputReaderGoneException)
        {
            throw new OutputWriteFailedException(failure.Message, failure.HResult);
        }
    }

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

    /// <inheritdoc/>
    public override void Flush()
    {
        // Nothing is held back.
    }

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();

    private static void ThrowUnless(bool isSupported)
    {
        if (!isSupported)
        {
            throw new NotSupportedException();
        }
    }
}
