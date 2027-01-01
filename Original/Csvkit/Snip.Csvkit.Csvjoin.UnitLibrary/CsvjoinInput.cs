using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvjoin;

/// <summary>
/// The files csvjoin opens with <c>_open_input_file</c> (<c>csvkit/cli.py</c> lines 269-294) for agate's
/// <c>from_csv</c> to read: standard input (<c>sys.stdin</c>, one object shared by every <c>-</c> or empty path,
/// closed after its table is read) or a lazily opened file.
/// </summary>
internal static class CsvjoinInput
{
    /// <summary>Standard input, read once and shared by every open of it.</summary>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="encoding">The <c>-e</c>/<c>--encoding</c> codec name.</param>
    /// <returns>The input.</returns>
    public static AgateCsvInput StandardInput(TextReader standardInput, string encoding)
    {
        CsvkitInputFile file = CsvkitInputFile.StandardInput(standardInput, encoding);
        return new(true, () => [.. file.Lines], () => file.BufferBytes);
    }

    /// <summary>The file at <paramref name="path"/>, opened when it is first read (<c>LazyFile</c>).</summary>
    /// <param name="path">The path.</param>
    /// <param name="encoding">The <c>-e</c>/<c>--encoding</c> codec name.</param>
    /// <param name="openFile">Opens a file for reading.</param>
    /// <returns>The input.</returns>
    public static AgateCsvInput File(string path, string encoding, Func<string, Stream> openFile) =>
        new(false, () => [.. CsvkitInputFile.Open(path, encoding, TextReader.Null, openFile).Lines]);
}
