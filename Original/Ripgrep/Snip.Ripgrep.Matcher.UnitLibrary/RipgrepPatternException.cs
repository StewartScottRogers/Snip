namespace Snip.Ripgrep.Matcher;

/// <summary>ripgrep refuses the patterns: its whole error text, which it prints before exiting with 2.</summary>
public sealed class RipgrepPatternException : Exception
{
    /// <summary>Creates the exception from ripgrep's error text.</summary>
    /// <param name="errorText">What ripgrep writes to standard error, ending in a line feed.</param>
    public RipgrepPatternException(string errorText)
        : base(errorText) => ErrorText = errorText;

    /// <summary>What ripgrep writes to standard error, ending in a line feed.</summary>
    public string ErrorText { get; }
}
