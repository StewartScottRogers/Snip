namespace Snip.Bat.Syntax.Definitions;

/// <summary>A .sublime-syntax file that cannot be read: the message names the line at fault.</summary>
public sealed class SyntaxDefinitionException : Exception
{
    /// <summary>Creates the exception for one line of the definition.</summary>
    /// <param name="line">The one-based line number the fault is on.</param>
    /// <param name="problem">What is wrong on that line.</param>
    public SyntaxDefinitionException(int line, string problem)
        : base($"line {line}: {problem}")
    {
        Line = line;
        Problem = problem;
    }

    /// <summary>The one-based line number the fault is on.</summary>
    public int Line { get; }

    /// <summary>What is wrong on that line, without the line number.</summary>
    public string Problem { get; }
}
