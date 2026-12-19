namespace Snip.Bat;

/// <summary>A runtime error bat reports as <c>[bat error]: message</c> on standard error, with exit code 1.</summary>
/// <param name="message">bat's text after the <c>[bat error]: </c> prefix.</param>
internal sealed class BatErrorException(string message) : Exception(message)
{
    /// <summary>Writes an error as bat's <c>default_error_handler</c> does: a red <c>[bat error]</c> prefix, coloured whether or not colour is on.</summary>
    /// <param name="error">Standard error.</param>
    /// <param name="message">The error's text.</param>
    public static void Write(TextWriter error, string message) =>
        error.Write("\u001b[31m[bat error]\u001b[0m: " + message + "\n");

    /// <summary>Writes a warning as bat's <c>bat_warning!</c> macro does: a yellow <c>[bat warning]</c> prefix.</summary>
    /// <param name="error">Standard error.</param>
    /// <param name="message">The warning's text.</param>
    public static void WriteWarning(TextWriter error, string message) =>
        error.Write("\u001b[33m[bat warning]\u001b[0m: " + message + "\n");
}
