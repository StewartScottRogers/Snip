namespace Snip.Bat.Themes.Engine;

/// <summary>Thrown when a <c>.tmTheme</c> file is not a theme syntect can load.</summary>
public sealed class ThemeReadException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="ThemeReadException"/> class.</summary>
    public ThemeReadException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ThemeReadException"/> class with a message.</summary>
    /// <param name="message">What is wrong with the theme.</param>
    public ThemeReadException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ThemeReadException"/> class with a message and its cause.</summary>
    /// <param name="message">What is wrong with the theme.</param>
    /// <param name="innerException">The error that caused it.</param>
    public ThemeReadException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
