namespace Snip.StandardStreams;

/// <summary>One of the process's open standard streams, read or written with one system call at a time.</summary>
internal interface IStandardDescriptor
{
    /// <summary>Reads what is there, waiting a while for it.</summary>
    /// <param name="buffer">Where the bytes go; not empty.</param>
    /// <returns>How many bytes were read, 0 at the end of the input, or null when nothing came and it must be asked again.</returns>
    /// <exception cref="IOException">The system refused the read.</exception>
    int? Read(Span<byte> buffer);

    /// <summary>Writes as many of the bytes as the system takes at once.</summary>
    /// <param name="bytes">The bytes; not empty.</param>
    /// <returns>How many were written, 0 when none could be yet.</returns>
    /// <exception cref="OutputReaderGoneException">The program reading the pipe has gone.</exception>
    /// <exception cref="IOException">The system refused the write.</exception>
    int Write(ReadOnlySpan<byte> bytes);

    /// <summary>Finds the name of the Windows pipe the stream is.</summary>
    /// <returns>The name, such as <c>\name</c>, or <see langword="null"/> when the stream is no named pipe, or the system does not tell.</returns>
    string? FindPipeName();
}
