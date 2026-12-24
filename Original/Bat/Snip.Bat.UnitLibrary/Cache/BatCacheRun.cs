using Snip.Bat.Options;
using Snip.Command.Abstractions;

namespace Snip.Bat.Cache;

/// <summary>bat's <c>cache</c> subcommand (<c>run_cache_subcommand</c>, src/bin/bat/main.rs, and src/bin/bat/assets.rs).
/// Snip keeps one cache file of its own there and never touches bat's (ADR-0355).</summary>
/// <param name="system">The environment.</param>
/// <param name="output">Standard output.</param>
internal sealed class BatCacheRun(BatSystem system, TextWriter output)
{
    private static readonly string[] Cleared = ["theme set cache", "syntax set cache", "metadata file"];

    /// <summary>Runs the subcommand.</summary>
    /// <param name="options">Its options.</param>
    /// <exception cref="BatNotYetPortedException"><c>--build</c> was given with <c>--acknowledgements</c>.</exception>
    /// <exception cref="BatErrorException">The cache cannot be built.</exception>
    public void Run(BatCacheOptions options)
    {
        if (options.Help)
        {
            output.Write(BatInformationTexts.CacheHelp(options.ShortHelp, BatCommand.ProgramName + " cache"));
        }
        else if (options.Build)
        {
            Build(options);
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

    private void Build(BatCacheOptions options)
    {
        if (options.Acknowledgements)
        {
            throw new BatNotYetPortedException("cache --build --acknowledgements");
        }

        new CustomAssetsBuilder(system.UserFiles, output).Build(options.Source ?? system.ConfigDirectory, options.Target ?? system.CacheDirectory, options.Blank);
    }

    // The first of bat's three lines tells what became of the file that holds all three; the others then hold for it too.
    private void Clear(string directory)
    {
        string outcome = Delete(new CustomAssetsFile(system.UserFiles, directory));
        foreach (string description in Cleared)
        {
            output.Write($"Clearing {description} ... {outcome}\n");
        }
    }

    private string Delete(CustomAssetsFile file)
    {
        if (!file.IsPresent)
        {
            return "skipped (not present)";
        }

        string? error = file.FindReasonToKeep() ?? system.UserFiles.DeleteFile(file.FullName);
        return error is null ? "okay" : $"could not remove the cache file {RustDebugText.Quote(file.FullName)}: {error}";
    }
}
