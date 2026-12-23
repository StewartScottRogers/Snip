using System.Text;
using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Arguments.Common;

/// <summary>
/// csvkit 2.2.0's <c>_install_exception_handler</c> (<c>csvkit/cli.py</c> lines 332-350) and the exit status
/// 1 Python gives an uncaught exception: <c>&lt;Type&gt;: &lt;message&gt;</c> on standard error, or the
/// encoding hint for a <c>UnicodeDecodeError</c>.
/// </summary>
public static class CsvkitExceptionHandler
{
    /// <summary>The exit status of a tool that ends with an uncaught exception.</summary>
    public const int ExitCode = 1;

    /// <summary>Writes the handler's text for <paramref name="error"/> to <paramref name="standardError"/>.</summary>
    /// <param name="error">The exception the tool raised.</param>
    /// <param name="verbose">Whether <c>-v</c>/<c>--verbose</c> was given.</param>
    /// <param name="encoding">The <c>-e</c>/<c>--encoding</c> value.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns><see cref="ExitCode"/>.</returns>
    public static int Report(Exception error, bool verbose, string encoding, TextWriter standardError)
    {
        ArgumentNullException.ThrowIfNull(standardError);
        standardError.Write(FormatReport(error, verbose, encoding));
        return ExitCode;
    }

    /// <summary>
    /// The handler's text: without <c>-v</c>, the encoding hint for a <c>UnicodeDecodeError</c> and
    /// <c>&lt;Type&gt;: &lt;message&gt;</c> for any other, the type's unqualified <c>__name__</c>. With
    /// <c>-v</c>, the last line of Python's traceback: the qualified type, then <c>: &lt;message&gt;</c>
    /// unless the message is empty (ADR-0083).
    /// </summary>
    /// <param name="error">The exception the tool raised.</param>
    /// <param name="verbose">Whether <c>-v</c>/<c>--verbose</c> was given.</param>
    /// <param name="encoding">The <c>-e</c>/<c>--encoding</c> value.</param>
    /// <returns>The text, ending in a newline.</returns>
    public static string FormatReport(Exception error, bool verbose, string encoding)
    {
        ArgumentNullException.ThrowIfNull(error);
        string typeName = QualifiedTypeName(error);
        if (verbose)
        {
            return error.Message.Length == 0 ? $"{typeName}\n" : $"{typeName}: {error.Message}\n";
        }

        return typeName == "UnicodeDecodeError"
            ? $"Your file is not \"{encoding}\" encoded. Please specify the correct encoding with the --encoding flag. Use the -v flag to see the complete error.\n"
            : $"{typeName[(typeName.LastIndexOf('.') + 1)..]}: {error.Message}\n";
    }

    private static string QualifiedTypeName(Exception error) => error switch
    {
        PythonException python => python.TypeName,
        DecoderFallbackException => "UnicodeDecodeError",
        AgateFieldSizeLimitException => "agate.exceptions.FieldSizeLimitError",
        _ => error.GetType().Name,
    };
}
