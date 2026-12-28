using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.Csvsql;

/// <summary>
/// csvsql's lazy opening of every <c>FILE</c> (csvsql.py lines 142-144, <c>_open_input_file</c> in <c>csvkit/cli.py</c>
/// lines 269-294): a file is opened when first read (<c>LazyFile</c>); standard input is <c>sys.stdin</c>, its encoding
/// reconfigured on each open (an unknown codec raises <c>LookupError</c> there).
/// </summary>
internal static class CsvsqlInputs
{
    /// <summary>
    /// Opens every path. Standard input is one object, so only the first <c>-</c> or empty path reads its lines;
    /// <c>from_csv</c> reads each later one at end of file, as an empty input.
    /// </summary>
    /// <param name="paths">The <c>FILE ...</c> operands.</param>
    /// <param name="encoding">The <c>-e</c>/<c>--encoding</c> codec name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="openFile">Opens a file for reading.</param>
    /// <returns>The inputs, in order.</returns>
    internal static List<CsvsqlInput> Open(IReadOnlyList<string> paths, string encoding, TextReader standardInput, Func<string, Stream> openFile)
    {
        SharedStandardInput sharedStandardInput = new(standardInput, encoding);
        return [.. paths.Select(path => new CsvsqlInput(path, path is "" or "-" ? sharedStandardInput.Open() : File(path, encoding, openFile)))];
    }

    private static AgateCsvInput File(string path, string encoding, Func<string, Stream> openFile) =>
        new(false, () => [.. CsvkitInputFile.Open(path, encoding, TextReader.Null, openFile).Lines]);

    /// <summary><c>sys.stdin</c>: each open reconfigures its encoding; only the first open's reader sees its lines.</summary>
    private sealed class SharedStandardInput(TextReader standardInput, string encoding)
    {
        private bool opened;

        internal AgateCsvInput Open()
        {
            PythonCodecs.Decode([], encoding);
            if (opened)
            {
                return AgateCsvInput.FromLines([], isStandardInput: true);
            }

            opened = true;
            CsvkitInputFile file = CsvkitInputFile.StandardInput(standardInput, encoding);
            return new AgateCsvInput(true, () => [.. file.Lines], () => file.BufferBytes);
        }
    }
}
