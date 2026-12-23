using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvpy;

/// <summary>
/// What csvpy's <c>filename = self.input_file.name</c> (csvpy.py lines 41-42) does to a <c>LazyFile</c>
/// (<c>csvkit/cli.py</c> lines 49-51 and 66-69): opens the file as <c>open(path, mode='rt', encoding=...)</c>
/// opens it, without reading a byte. The file is opened first (an <c>OSError</c>, see <see cref="PythonOpenError"/>, or
/// <c>ValueError</c> for a name holding a NUL), then the codec is looked up (<c>LookupError</c>).
/// </summary>
internal static class CsvpyFileOpening
{
    /// <summary>Opens and closes <paramref name="path"/>, then looks up <paramref name="encoding"/>, raising what Python's <c>open</c> raises.</summary>
    /// <param name="path">The <c>FILE</c> operand.</param>
    /// <param name="encoding">The <c>-e</c>/<c>--encoding</c> codec name.</param>
    /// <param name="openFile">Opens a file for reading.</param>
    /// <exception cref="PythonException">The file cannot be opened, or the codec is unknown.</exception>
    internal static void Open(string path, string encoding, Func<string, Stream> openFile)
    {
        if (path.Contains('\0'))
        {
            throw new PythonException("ValueError", "embedded null character");
        }

        try
        {
            openFile(path).Dispose();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw PythonOpenError.From(error, path);
        }
        catch (ArgumentException)
        {
            // On Windows .NET takes a blank name for no path; the system finds no such file (ADR-0300).
            throw PythonOpenError.From(new FileNotFoundException(), path);
        }

        LookUpCodec(encoding);
    }

    /// <summary>Looks up <paramref name="encoding"/> as <c>TextIOWrapper</c> and <c>sys.stdin.reconfigure</c> do, decoding nothing.</summary>
    /// <param name="encoding">The codec name.</param>
    /// <exception cref="PythonException"><c>LookupError: unknown encoding: &lt;name&gt;</c>.</exception>
    internal static void LookUpCodec(string encoding) => _ = PythonCodecs.Decode([], encoding);
}
