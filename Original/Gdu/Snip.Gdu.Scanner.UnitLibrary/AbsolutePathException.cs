namespace Snip.Gdu.Scanner;

/// <summary>Thrown by <see cref="IScanFileSystem.GetFullPath"/> when a path cannot be made absolute.</summary>
public sealed class AbsolutePathException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="AbsolutePathException"/> class with no reason.</summary>
    public AbsolutePathException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AbsolutePathException"/> class.</summary>
    /// <param name="message">The whole text gdu prints after <c>Error: </c> (Go's error text).</param>
    public AbsolutePathException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AbsolutePathException"/> class.</summary>
    /// <param name="message">The whole text gdu prints after <c>Error: </c> (Go's error text).</param>
    /// <param name="innerException">The failure that caused it.</param>
    public AbsolutePathException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
