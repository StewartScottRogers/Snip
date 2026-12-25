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
    /// <returns>Its text, a byte order mark included, or why it could not be read in Go's words (<c>open x: ...</c>, or <c>read x: ...</c> once it was open).</returns>
    MillerFileRead ReadText(string path);

    /// <summary>Opens an input file for its records.</summary>
    /// <param name="path">The file.</param>
    /// <returns>Its bytes, which <see cref="MillerInputOpener"/> decompresses and decodes.</returns>
    /// <exception cref="IOException">The file cannot be opened; the message is Go's (<c>open x: ...</c>).</exception>
    Stream OpenInput(string path);

    /// <summary>Opens a file that a verb's own flag names (<c>template -t</c>), so that the verb reads no more of it than it needs.</summary>
    /// <param name="path">The file.</param>
    /// <returns>Its bytes. Reading them throws an <see cref="IOException"/> with Go's message too (<c>read x: ...</c>).</returns>
    /// <exception cref="IOException">The file cannot be opened, or is a folder; the message is Go's.</exception>
    Stream OpenVerbFile(string path);

    /// <summary>Lists a folder, for the wildcards in the arguments.</summary>
    /// <param name="path">The folder.</param>
    /// <returns>The names of its files and folders, hidden ones too, in no particular order; <see langword="null"/> when it is no folder or cannot be listed.</returns>
    IReadOnlyList<string>? NamesInFolder(string path);

    /// <summary>Makes a folder and the missing folders above it (<c>split --folder</c>). A folder that exists is left as it is.</summary>
    /// <param name="path">The folder.</param>
    /// <exception cref="IOException">It cannot be made; the message is Go's (<c>mkdir x: ...</c>), naming the folder that failed.</exception>
    void CreateDirectory(string path);

    /// <summary>Throws when nothing has a name, as Go's <c>os.IsNotExist</c> tells it. Any other reason why it cannot be looked at, such as a name no file can have, throws nothing.</summary>
    /// <param name="path">The name.</param>
    /// <exception cref="IOException">Nothing has it; the message is Go's (<c>stat x: no such file or directory</c>).</exception>
    void ThrowIfNotFound(string path);

    /// <summary>Makes a new, empty file beside a file, to replace it (<c>-I</c>). The original is only read, and from here on may not be opened for writing.</summary>
    /// <param name="path">The original.</param>
    /// <returns>The replacement, which its caller disposes.</returns>
    /// <exception cref="IOException">The original is missing, a folder, a device or not readable, or no file can be made beside it; the message is Go's.</exception>
    IMillerReplacementFile CreateReplacement(string path);
}
