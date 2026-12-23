using Snip.Bat.Options;
using Snip.Command.Abstractions;

namespace Snip.Bat.Cache;

/// <summary>bat's <c>cache</c> subcommand (<c>run_cache_subcommand</c>, src/bin/bat/main.rs, and src/bin/bat/assets.rs).
/// Building a cache is not ported (ADR-0239).</summary>
/// <param name="system">The environment.</param>
/// <param name="output">Standard output.</param>
internal sealed class BatCacheRun(BatSystem system, TextWriter output)
{
    // The only files --clear removes, whatever else the directory holds.
    private static readonly (string FileName, string Description)[] ClearedFiles =
    [
        ("themes.bin", "theme set cache"),
        ("syntaxes.bin", "syntax set cache"),
        ("metadata.yaml", "metadata file"),
    ];

    /// <summary>Runs the subcommand.</summary>
    /// <param name="options">Its options.</param>
    /// <exception cref="BatNotYetPortedException"><c>--build</c> was given.</exception>
    public void Run(BatCacheOptions options)
    {
        if (options.Help)
        {
            output.Write(BatInformationTexts.CacheHelp(options.ShortHelp, BatCommand.ProgramName + " cache"));
        }
        else if (options.Build)
        {
            throw new BatNotYetPortedException("cache --build");
        }
        else if (options.Clear)
        {
            Clear(options.Target ?? system.CacheDirectory);
        }
        else
        {
            // Without arguments clap has not run the subcommand's own help, so the usage line lacks the program's name.
            output.Write(BatInformationTexts.CacheHelp(shortHelp: true, "cache"));
        }
    }

    private void Clear(string directory)
    {
        foreach ((string fileName, string description) in ClearedFiles)
        {
            output.Write($"Clearing {description} ... {Delete(Path.Combine(directory, fileName))}\n");
        }
    }

    private string Delete(string path)
    {
        if (!system.UserFiles.Exists(path))
        {
            return "skipped (not present)";
        }

        string? error = system.UserFiles.DeleteFile(path);
        return error is null ? "okay" : $"could not remove the cache file {RustDebugText.Quote(path)}: {error}";
    }
}
