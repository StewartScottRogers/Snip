namespace Snip.Jq.Evaluator.Modules;

/// <summary>
/// What jq-1.8.2's main.c gives its module linker: the library search path (<c>-L</c>, or the default), the directory
/// of the jq executable (<c>$ORIGIN</c>), the directory of the program (the current directory, or the <c>-f</c>
/// file's), the home directory <c>~</c> stands for and <c>~/.jq</c> is found in, and the files. jq reads none of these
/// from <c>JQ_LIBRARY_PATH</c> or <c>JQ_ORIGIN</c> environment variables (measured).
/// </summary>
/// <param name="files">Where modules and data files are looked for and read.</param>
public sealed class JqModuleSettings(IJqModuleFiles files)
{
    /// <summary>Gets jq's search path when no <c>-L</c> is given: <c>~/.jq</c>, <c>$ORIGIN/../lib/jq</c>, <c>$ORIGIN/../lib</c>.</summary>
    public static IReadOnlyList<string> DefaultSearchPaths { get; } = ["~/.jq", "$ORIGIN/../lib/jq", "$ORIGIN/../lib"];

    /// <summary>Gets settings under which no module is ever found and there is no home directory.</summary>
    internal static JqModuleSettings None { get; } = new(new JqNoModuleFiles()) { SearchPaths = [] };

    /// <summary>Gets where modules and data files are looked for and read.</summary>
    public IJqModuleFiles Files { get; } = files ?? throw new ArgumentNullException(nameof(files));

    /// <summary>Gets the library search path <c>get_search_list</c> gives: the <c>-L</c> paths as jq resolved them, or <see cref="DefaultSearchPaths"/>.</summary>
    public IReadOnlyList<string> SearchPaths { get; init; } = DefaultSearchPaths;

    /// <summary>Gets the directory of the jq executable, which <c>$ORIGIN/</c> stands for and <c>get_jq_origin</c> gives.</summary>
    public string JqOrigin { get; init; } = ".";

    /// <summary>Gets the directory relative search paths of the main program start from, which <c>get_prog_origin</c> gives.</summary>
    public string ProgramOrigin { get; init; } = ".";

    /// <summary>Gets the home directory (<c>HOME</c>, or on Windows <c>USERPROFILE</c>), or <see langword="null"/> when there is none.</summary>
    public string? Home { get; init; }

    /// <summary>Gets the line ending of the error messages the linker writes: CR LF for jq's Windows build, LF elsewhere.</summary>
    public string Newline { get; init; } = "\n";
}
