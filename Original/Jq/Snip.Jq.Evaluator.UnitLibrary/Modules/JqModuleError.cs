using Snip.Jq.Parser;

namespace Snip.Jq.Evaluator.Modules;

/// <summary>
/// One message the module linker writes to stderr, rendered with the line ending the host asks for, and the order
/// the linker made it in so errors gathered from several definitions are reported in that order.
/// </summary>
internal sealed class JqModuleError
{
    private readonly Func<string, string> render;

    /// <summary>Initializes a new instance of the <see cref="JqModuleError"/> class.</summary>
    /// <param name="message">The message, for <see cref="JqSyntaxError.Message"/>.</param>
    /// <param name="sequence">The order the linker made it in.</param>
    /// <param name="render">Renders the message's stderr text with a line ending.</param>
    public JqModuleError(string message, int sequence, Func<string, string> render)
    {
        Error = new JqSyntaxError(message, 0, 0);
        Sequence = sequence;
        this.render = render;
    }

    /// <summary>Gets the error as the compilation lists it.</summary>
    public JqSyntaxError Error { get; }

    /// <summary>Gets the order the linker made it in.</summary>
    public int Sequence { get; }

    /// <summary>Gets each error once, in the order the linker made them.</summary>
    /// <param name="errors">The errors, perhaps repeated.</param>
    /// <returns>The distinct errors.</returns>
    public static IReadOnlyList<JqModuleError> Union(IEnumerable<JqModuleError> errors) => [.. errors.Distinct().OrderBy(error => error.Sequence)];

    /// <summary>Renders the message's stderr text.</summary>
    /// <param name="newline">The line ending.</param>
    /// <returns>The text.</returns>
    public string Render(string newline) => render(newline);
}
