using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvpy;

/// <summary>
/// What csvpy's <c>filename = self.input_file.name</c> (csvpy.py lines 41-42) does to a <c>LazyFile</c>
/// (<c>csvkit/cli.py</c> lines 49-51 and 66-69): opens the file as <c>open(path, mode='rt', encoding=...)</c>
/// opens it, without reading a byte. The file is opened first (<c>FileNotFoundError</c>,
/// <c>IsADirectoryError</c>, <c>PermissionError</c>), then the codec is looked up (<c>LookupError</c>).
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
        try
        {
            openFile(path).Dispose();
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new PythonException("FileNotFoundError", $"[Errno 2] No such file or directory: {PythonStrings.Repr(path)}");
        }
        catch (UnauthorizedAccessException)
        {
            throw Directory.Exists(path)
                ? new PythonException("IsADirectoryError", $"[Errno 21] Is a directory: {PythonStrings.Repr(path)}")
                : new PythonException("PermissionError", $"[Errno 13] Permission denied: {PythonStrings.Repr(path)}");
        }

        LookUpCodec(encoding);
    }

    /// <summary>Looks up <paramref name="encoding"/> as <c>TextIOWrapper</c> and <c>sys.stdin.reconfigure</c> do, decoding nothing.</summary>
    /// <param name="encoding">The codec name.</param>
    /// <exception cref="PythonException"><c>LookupError: unknown encoding: &lt;name&gt;</c>.</exception>
    internal static void LookUpCodec(string encoding) => _ = PythonCodecs.Decode([], encoding);
}
