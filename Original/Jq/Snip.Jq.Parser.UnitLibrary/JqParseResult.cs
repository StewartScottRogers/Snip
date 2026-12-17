using System.Text;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Parser;

/// <summary>
/// What parsing a jq program gave: its syntax tree, or the errors jq reports for it.
/// </summary>
public sealed class JqParseResult
{
    private readonly byte[] source;

    /// <summary>
    /// Initializes a new instance of the <see cref="JqParseResult"/> class.
    /// </summary>
    /// <param name="source">The program's UTF-8 bytes.</param>
    /// <param name="program">The syntax tree, or <see langword="null"/> when there are errors.</param>
    /// <param name="errors">The errors, in the order jq reports them.</param>
    public JqParseResult(byte[] source, JqProgram? program, IReadOnlyList<JqSyntaxError> errors)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(errors);
        this.source = source;
        Program = program;
        Errors = errors;
    }

    /// <summary>
    /// Gets the syntax tree, or <see langword="null"/> when the program has errors (jq discards it then).
    /// </summary>
    public JqProgram? Program { get; }

    /// <summary>
    /// Gets the errors, in the order jq reports them; empty when the program parsed.
    /// </summary>
    public IReadOnlyList<JqSyntaxError> Errors { get; }

    /// <summary>
    /// Gets the 1-based line a byte offset of the program is on.
    /// </summary>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The line number.</returns>
    public int LineOf(int offset) => 1 + source.AsSpan(0, offset).Count((byte)'\n');

    /// <summary>
    /// Renders every error as jq writes it to stderr, without the closing <c>jq: N compile errors</c> line.
    /// </summary>
    /// <param name="newline">The line ending to write: CR LF for jq's Windows build, LF elsewhere.</param>
    /// <returns>The rendered errors.</returns>
    public string RenderErrors(string newline)
    {
        StringBuilder text = new();
        foreach (JqSyntaxError error in Errors)
        {
            text.Append(JqErrorRenderer.Render(source, error, newline));
        }

        return text.ToString();
    }
}
