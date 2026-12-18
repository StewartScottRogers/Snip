using Snip.Bat.Options;
using Snip.Bat.Syntax.Selection.Catalogue;
using Snip.Bat.Themes.Selection;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>One run of bat after its command line parsed, translated from <c>run</c> in src/bin/bat/main.rs: the
/// information options first, then the inputs and settings, then a listing or the controller.</summary>
/// <param name="system">The environment.</param>
/// <param name="invocation">The standard streams.</param>
internal sealed class BatRun(BatSystem system, SnipInvocation invocation)
{
    /// <summary>Runs bat.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>bat's exit code: 0, 1 when an input failed or a runtime error stopped the run, 2 for what is not yet ported.</returns>
    public int Run(BatOptions options)
    {
        try
        {
            return RunInformationOption(options) ?? RunInputs(options);
        }
        catch (BatErrorException error)
        {
            BatErrorException.Write(invocation.Error, error.Message);
            return 1;
        }
        catch (BatNotYetPortedException notYetPorted)
        {
            invocation.Error.Write(notYetPorted.Message);
            return BatNotYetPortedException.ExitCode;
        }
    }

    // clap prints the version during the parse, before bat sees --help; bat answers --help, then --diagnostic and
    // --completion, before it reads any input.
    private int? RunInformationOption(BatOptions options)
    {
        string? text = options switch
        {
            { Version: true } => BatInformationTexts.Version,
            { Help: true } => HelpText(options),
            _ => DiagnosticOrCompletion(options),
        };
        return text is null ? null : Write(text);
    }

    private string? DiagnosticOrCompletion(BatOptions options) => options.Diagnostic
        ? throw new BatNotYetPortedException("--diagnostic")
        : options.Completion is BatCompletionShell shell ? BatInformationTexts.Completion(shell, system.Windows) : null;

    private static string HelpText(BatOptions options) => options.Color == BatWhen.Always
        ? throw new BatNotYetPortedException("colour output (-f, --color=always)")
        : options.ShortHelp ? BatInformationTexts.ShortHelp : BatInformationTexts.LongHelp;

    private int RunInputs(BatOptions options)
    {
        IReadOnlyList<BatInput> inputs = BatInput.FromOptions(options);
        BatSettings settings = BatSettings.Resolve(options, system, invocation.Error);
        string? listing = Listing(options, settings);
        if (listing is not null)
        {
            return Write(listing);
        }

        return new BatController(settings, system, invocation).Run(inputs) ? 0 : 1;
    }

    private string? Listing(BatOptions options, BatSettings settings)
    {
        if (options.ListLanguages)
        {
            return ListLanguages(settings);
        }

        return options.ListThemes ? ListThemes(options, settings) : PathListing(options);
    }

    // The hidden options that print a path, in the order main.rs tries them, and those not yet ported between them.
    private string? PathListing(BatOptions options) => options.ConfigFile
        ? system.ConfigFile + "\n"
        : options.GenerateConfigFile ? throw new BatNotYetPortedException("--generate-config-file") : DirectoryListing(options);

    private string? DirectoryListing(BatOptions options) => options.ConfigDir
        ? system.ConfigDirectory + "\n"
        : options.CacheDir ? system.CacheDirectory + "\n" : AcknowledgementsListing(options);

    private static string? AcknowledgementsListing(BatOptions options) =>
        options.Acknowledgements ? throw new BatNotYetPortedException("--acknowledgements") : null;

    // Decorated, bat lays the list out as a table to the terminal width; only the piped list is ported.
    private static string ListLanguages(BatSettings settings) => settings.LoopThrough
        ? LanguageList.Format(BatController.Catalogue, settings.Mapping.Rules)
        : throw new BatNotYetPortedException("--list-languages with decorations");

    private string ListThemes(BatOptions options, BatSettings settings)
    {
        using StringWriter listing = new();
        string selected = ThemeSelector.SelectThemeName(ThemeOptions.FromArguments(options.Theme, options.ThemeDark, options.ThemeLight, _ => null), invocation.Error);
        ThemeListing.Write(listing, EmbeddedThemes.Names, selected, settings.LoopThrough);
        return listing.ToString();
    }

    private int Write(string text)
    {
        invocation.Output.Write(text);
        return 0;
    }
}
