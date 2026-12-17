namespace Snip.Gdu.Scanner;

/// <summary>Thrown by <see cref="IScanFileSystem.ReadDirectory"/> when a directory cannot be read.</summary>
public sealed class DirectoryReadException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="DirectoryReadException"/> class with no reason.</summary>
    public DirectoryReadException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DirectoryReadException"/> class.</summary>
    /// <param name="message">The reason as gdu prints it after the path (Go's error text).</param>
    public DirectoryReadException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DirectoryReadException"/> class.</summary>
    /// <param name="message">The reason as gdu prints it after the path (Go's error text).</param>
    /// <param name="innerException">The failure that caused it.</param>
    public DirectoryReadException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
