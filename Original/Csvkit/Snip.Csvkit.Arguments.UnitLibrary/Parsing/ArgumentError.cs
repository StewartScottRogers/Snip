namespace Snip.Csvkit.Arguments.Parsing;

/// <summary>argparse's <c>ArgumentError</c>: the message <c>parser.error</c> prints after <c>&lt;prog&gt;: error: </c>.</summary>
internal sealed class ArgumentError : Exception
{
    internal ArgumentError(ParserAction? action, string message)
        : base(action is null ? message : $"argument {action.Name}: {message}")
    {
    }
}
