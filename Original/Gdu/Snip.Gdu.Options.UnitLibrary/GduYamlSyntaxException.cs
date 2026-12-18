using System.Globalization;

namespace Snip.Gdu.Options;

/// <summary>
/// A syntax error in a config file, with the marks yaml.v3 picks its <c>line N</c> from: the
/// context's start (the mapping, sequence, flow collection or quote being read) and the problem's.
/// </summary>
internal sealed class GduYamlSyntaxException : Exception
{
    /// <summary>The problem line that stands for the end of the text.</summary>
    public const int StreamEnd = 0;

    /// <summary>A scanner error: yaml.v3 names the line one past its 0-based mark.</summary>
    /// <param name="problem">yaml.v3's problem text.</param>
    /// <param name="contextLine">The 1-based line the context starts on.</param>
    /// <param name="problemLine">The 1-based line of the problem, or <see cref="StreamEnd"/>.</param>
    public static GduYamlSyntaxException Scanner(string problem, int contextLine, int problemLine) => new(problem, true, contextLine, problemLine);

    /// <summary>A parser error: yaml.v3 names the line of its 0-based mark, so one before the 1-based line.</summary>
    /// <param name="problem">yaml.v3's problem text.</param>
    /// <param name="contextLine">The 1-based line the context starts on, or 0 for none.</param>
    /// <param name="problemLine">The 1-based line of the problem, or <see cref="StreamEnd"/>.</param>
    public static GduYamlSyntaxException Parser(string problem, int contextLine, int problemLine) => new(problem, false, contextLine, problemLine);

    private GduYamlSyntaxException(string problem, bool scanner, int contextLine, int problemLine)
        : base(problem)
    {
        IsScannerError = scanner;
        ContextLine = contextLine;
        ProblemLine = problemLine;
    }

    /// <summary>Whether the scanner (not the parser) found the problem.</summary>
    public bool IsScannerError { get; }

    /// <summary>The 1-based line the context starts on, or 0 for none.</summary>
    public int ContextLine { get; }

    /// <summary>The 1-based line of the problem, or <see cref="StreamEnd"/>.</summary>
    public int ProblemLine { get; }

    /// <summary>
    /// The error as yaml.v3 prints it: <c>yaml: line N: problem</c>, where the 0-based mark is the
    /// context's unless that is on the first line, then the problem's; no line at all when the mark
    /// is on the first line.
    /// </summary>
    /// <param name="lastLine">The 1-based line the text ends on.</param>
    public string Describe(int lastLine)
    {
        int problemLine = ProblemLine == StreamEnd ? lastLine : ProblemLine;
        int mark = (ContextLine > 1 ? ContextLine : problemLine) - 1;
        if (mark == 0)
        {
            return $"yaml: {Message}";
        }

        int shown = IsScannerError ? mark + 1 : mark;
        return string.Create(CultureInfo.InvariantCulture, $"yaml: line {shown}: {Message}");
    }
}
