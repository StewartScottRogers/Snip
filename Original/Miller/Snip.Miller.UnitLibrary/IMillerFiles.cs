using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.Options;

namespace Snip.Miller;

/// <summary>
/// The files <c>snip data</c> opens: input files, <c>.mlrrc</c>, <c>-s</c> and <c>--files</c> lists, <c>put -f</c>
/// programs, what redirects, <c>tee</c> and <c>split</c> write, and the paths <c>stat</c> reads.
/// </summary>
internal interface IMillerFiles : IDslProgramFileReader, IDslOutputFiles, IMillerFileStatusReader
{
    /// <summary>Reads a whole small file: <c>.mlrrc</c>, an <c>-s</c> argument file or a <c>--files</c> list.</summary>
    /// <param name="path">The file.</param>
    /// <returns>Its text, or why it could not be read in Go's words (<c>open x: ...</c>).</returns>
    MillerFileRead ReadText(string path);

    /// <summary>Opens an input file for its records.</summary>
    /// <param name="path">The file.</param>
    /// <returns>Its bytes, which <see cref="MillerInputOpener"/> decompresses and decodes.</returns>
    /// <exception cref="IOException">The file cannot be opened; the message is Go's (<c>open x: ...</c>).</exception>
    Stream OpenInput(string path);

    /// <summary>Makes a folder and the missing folders above it (<c>split --folder</c>). A folder that exists is left as it is.</summary>
    /// <param name="path">The folder.</param>
    /// <exception cref="IOException">It cannot be made; the message is Go's (<c>mkdir x: ...</c>), naming the folder that failed.</exception>
    void CreateDirectory(string path);
}
