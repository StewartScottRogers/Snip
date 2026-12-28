using System.Text;
using Snip.Bat.ColourSchemes;
using Snip.Bat.Options;
using Snip.Bat.Pager;
using Snip.Bat.Themes.Selection;
using Snip.Bat.UserFiles;
using Snip.Command.Abstractions;
using Snip.SideEffects;

namespace Snip.Bat.Diagnostics;

/// <summary>bat's <c>--diagnostic</c> (<c>invoke_bugreport</c>, src/bin/bat/main.rs): facts about the machine and bat's settings, in
/// Markdown, for a bug report. The sections are the bugreport crate 0.6.0's (MIT, Bat.md); ADR-0239 says which differ.</summary>
/// <param name="system">The environment.</param>
/// <param name="invocation">The command line.</param>
/// <param name="themes">Asks the terminal for its colour scheme.</param>
internal sealed class BatDiagnosticReport(BatSystem system, SnipInvocation invocation, BatThemeChoice themes)
{
    private const string DefaultPager = "less";

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private static readonly string[] Variables =
    [
        "BAT_CACHE_PATH",
        "BAT_CONFIG_DIR",
        "BAT_CONFIG_PATH",
        "BAT_OPTS",
        "BAT_PAGER",
        "BAT_PAGING",
        "BAT_STYLE",
        "BAT_TABS",
        "BAT_THEME",
        "BAT_WIDTH",
        "BAT_THEME_DARK",
        "BAT_THEME_LIGHT",
        "COLORTERM",
        "LANG",
        "LC_ALL",
        "LESS",
        "MANPAGER",
        "NO_COLOR",
        "PAGER",
        "SHELL",
        "TERM",
        "XDG_CACHE_HOME",
        "XDG_CONFIG_HOME",
    ];

    // A shell of MSYS2 or Git for Windows sets MSYSTEM.
    private readonly bool unixShell = !system.Windows || system.ReadVariable("MSYSTEM") is not null;

    /// <summary>Writes the report.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The report.</returns>
    public string Write(BatOptions options)
    {
        BatPlatform platform = system.ReadPlatform();
        return Section("Software version", BatInformationTexts.Version)
            + Section("Operating system", List([$"OS: {platform.OperatingSystem}", $"Kernel: {platform.Kernel}"]))
            + Section("Command-line", Code("bash", string.Join(' ', invocation.Arguments.Select(Escape).Prepend("snip view"))))
            + Section("Environment variables", Code("bash", string.Join('\n', Variables.Select(DescribeVariable))))
            + Section("System Config file", DescribeFile(system.SystemConfigFile))
            + Section("Config file", DescribeFile(system.ConfigFile))
            + Section("Custom assets metadata", DescribeFile(Path.Combine(system.CacheDirectory, "metadata.yaml")))
            + Section("Custom assets", DescribeDirectory(system.CacheDirectory))
            + Section("Detected terminal color scheme", DescribeColourScheme())
            + Section("Compile time information", List(platform.ProgramFacts))
            + (DescribePager(options.Pager) is string pager ? Section("Less version", pager) : string.Empty)
            + "\n";
    }

    private static string Section(string title, string body) => $"#### {title}\n\n{body}\n";

    private static string Code(string language, string code) => $"```{language}\n{code}\n```\n";

    private static string List(IEnumerable<string> entries) => string.Concat(entries.Select(entry => $"- {entry}\n"));

    private string Escape(string text) => ShellEscape.Escape(text, unixShell);

    private string DescribeVariable(string name) => $"{name}={(system.ReadVariable(name) is string value ? Escape(value) : "<not set>")}";

    private string DescribeFile(string path)
    {
        BatFileContents contents = system.UserFiles.Read(path);
        if (contents.Bytes is null)
        {
            return $"Could not read contents of '{path}': {contents.Error}.\n";
        }

        try
        {
            return Code(string.Empty, StrictUtf8.GetString(contents.Bytes).TrimEnd());
        }
        catch (DecoderFallbackException)
        {
            return $"Could not read contents of '{path}': stream did not contain valid UTF-8.\n";
        }
    }

    private string DescribeDirectory(string path)
    {
        if (!system.UserFiles.Exists(path))
        {
            return $"'{path}' not found\n";
        }

        BatDirectoryContents contents = system.UserFiles.List(path);
        return contents switch
        {
            { Error: string error } => $"'{path}' not read: {error}\n",
            { Entries.Count: 0 } => $"'{path}' is empty\n",
            _ => List(contents.Entries.Select(DescribeEntry).Order(StringComparer.Ordinal)),
        };
    }

    private string DescribeEntry(BatDirectoryEntry entry) => entry switch
    {
        { IsDirectory: true } => entry.Name + (system.Windows ? '\\' : '/'),
        { Length: long length } => $"{entry.Name}, {length} bytes",
        _ => entry.Name,
    };

    private string DescribeColourScheme() => themes.DetectColourScheme() switch
    {
        null => "not detected\n",
        ColourScheme.Light => "light\n",
        _ => "dark\n",
    };

    // Runs the pager, whichever it is, with --version. Where no program may run the section is left out, as it is where
    // bat finds no pager: the caller did not ask for a program (ADR-0213).
    private string? DescribePager(string? pagerOption)
    {
        if (SideEffectGate.IsRefusing)
        {
            return null;
        }

        string program = ChoosePager(pagerOption);
        string? path = PagerProgramSearch.Find(program, system.ReadVariable("PATH"), system.Windows, system.Pagers.IsProgram);
        return (path, system.Windows) switch
        {
            (null, true) => null,
            (null, false) => $"Could not run command '{program}': No such file or directory (os error 2)\n",
            (string found, bool windows) => DescribeAnswer(windows ? found : program, system.Pagers.AskVersion(program, found)),
        };
    }

    // bat takes less for a command it cannot split, an empty one and its builtin pager.
    private string ChoosePager(string? pagerOption)
    {
        try
        {
            return BatPager.Choose(pagerOption, system.ReadVariable, system.Windows) is { Kind: not BatPagerKind.Builtin } pager ? pager.Program : DefaultPager;
        }
        catch (BatErrorException)
        {
            return DefaultPager;
        }
    }

    private static string DescribeAnswer(string program, PagerVersionAnswer? answer)
    {
        if (answer is null)
        {
            return $"Could not run command '{program}'\n";
        }

        string text = Code(string.Empty, $"> {program} --version\n{answer.Output}{answer.Error}".TrimEnd());
        return answer.Succeeded ? text : $"{text}Command failed with exit code {answer.ExitCode}.\n";
    }
}
