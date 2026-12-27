using Snip.Jq.Evaluator.Modules;
using Snip.Jq.Options;

namespace Snip.Jq;

/// <summary>
/// The files jq-1.8.2 opens: modules and data files (<see cref="IJqModuleFiles"/>), <c>--slurpfile</c> and
/// <c>--rawfile</c> files (<see cref="IJqArgumentFileReader"/>), the <c>-f</c> program file and the input files. On
/// Windows every one is read in text mode (CR LF becomes LF, Ctrl-Z ends it).
/// </summary>
internal interface IJqFiles : IJqModuleFiles, IJqArgumentFileReader
{
    /// <summary>Reads a file as <c>jv_load_file</c> does: the <c>-f</c> program, and modules.</summary>
    /// <param name="path">The path as given.</param>
    /// <returns>The bytes, or why the file could not be opened.</returns>
    JqModuleFileContent Load(string path);

    /// <summary>Opens an input file named after the program, without reading it.</summary>
    /// <param name="path">The path as given.</param>
    /// <returns>The file, its bytes as they are on disk, or why it could not be opened.</returns>
    JqInputFile OpenInput(string path);
}
