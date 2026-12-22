using Snip.Globset;
using Snip.Ignore;
using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep.Selecting;

/// <summary>Turns ripgrep's <c>--no-ignore*</c> family of options into Snip.Ignore's.</summary>
internal static class IgnoreSettings
{
    /// <summary>The ignore files a run applies.</summary>
    /// <param name="settings">The parsed settings.</param>
    /// <param name="environment">The machine.</param>
    public static IgnoreOptions From(RipgrepSettings settings, RipgrepEnvironment environment)
    {
        IgnoreOptions options = new()
        {
            Rules = GlobRules.Ripgrep16,
            UseDotIgnore = false,
            UseGitIgnore = false,
            UseGitExclude = false,
            ExplicitIgnoreFiles = settings.NoIgnoreFiles ? [] : settings.IgnoreFiles,
            RequireGitRepository = !settings.NoRequireGit,
            CaseInsensitive = settings.IgnoreFileCaseInsensitive,
        };
        return settings.NoIgnore ? options : WithWalkedFiles(options, settings, environment);
    }

    private static IgnoreOptions WithWalkedFiles(IgnoreOptions options, RipgrepSettings settings, RipgrepEnvironment environment)
    {
        bool usesGit = !settings.NoIgnoreVcs;
        return options with
        {
            CustomFileNames = settings.NoIgnoreDot ? [] : [".rgignore"],
            UseDotIgnore = !settings.NoIgnoreDot,
            UseGitIgnore = usesGit,
            UseGitExclude = usesGit && !settings.NoIgnoreExclude,
            GlobalGitIgnoreFile = usesGit && !settings.NoIgnoreGlobal ? LocateGlobalExcludes(environment) : null,
            UseParentDirectories = !settings.NoIgnoreParent,
        };
    }

    private static string? LocateGlobalExcludes(RipgrepEnvironment environment) => GitGlobalExcludesFile.Locate(
        environment.IgnoreFiles,
        environment.WorkingDirectory,
        environment.ReadVariable(environment.IsWindows ? "USERPROFILE" : "HOME"),
        environment.ReadVariable("XDG_CONFIG_HOME"),
        environment.ReadVariable("GIT_CONFIG_GLOBAL"),
        environment.ReadVariable("GIT_CONFIG_SYSTEM"),
        GlobRules.Ripgrep16);
}
