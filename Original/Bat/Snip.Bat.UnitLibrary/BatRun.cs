using Snip.Bat.Cache;
using Snip.Bat.ColourSchemes;
using Snip.Bat.Decorations.Style;
using Snip.Bat.Diagnostics;
using Snip.Bat.Options;
using Snip.Bat.Pager;
using Snip.Bat.Syntax.Selection.Catalogue;
using Snip.Bat.UserFiles;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>One run of bat after its command line parsed, translated from <c>run</c> in src/bin/bat/main.rs: the
/// information options first, then the inputs and settings, then a listing or the controller.</summary>
/// <param name="system">The environment.</param>
/// <param name="invocation">The standard streams.</param>
internal sealed class BatRun(BatSystem system, SnipInvocation invocation)
{
    private readonly BatThemeChoice themes = new(system, invocation);
    private readonly TerminalState terminal = TerminalState.Of(system, invocation);

    /// <summary>Runs bat.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>bat's exit code: 0, 1 when an input failed or a runtime error stopped the run, 2 for what is not yet ported.</returns>
    public int Run(BatOptions options) => ReportFailure(() => RunInformationOption(options) ?? RunInputs(options));

    /// <summary>Runs the cache subcommand.</summary>
    /// <param name="options">Its parsed options.</param>
    /// <returns>0, 1 when the cache cannot be built, or 2 for what is not yet ported.</returns>
    public int Run(BatCacheOptions options) => ReportFailure(() =>
    {
        new BatCacheRun(system, invocation.Output).Run(options);
        return 0;
    });

    private int ReportFailure(Func<int> run)
    {
        try
        {
            return run();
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
            { Help: true } => null,
            _ => DiagnosticOrCompletion(options),
        };
        return text is not null ? Write(text) : options.Help ? PrintHelp(options) : null;
    }

    private string? DiagnosticOrCompletion(BatOptions options) => options.Diagnostic
        ? new BatDiagnosticReport(system, invocation, themes).Write(options)
        : options.Completion is BatCompletionShell shell ? BatInformationTexts.Completion(shell, system.Windows) : null;

    private int PrintHelp(BatOptions options)
    {
        new BatHelp(system, invocation, terminal, themes).Print(options);
        return 0;
    }

    private int RunInputs(BatOptions options)
    {
        IReadOnlyList<BatInput> inputs = BatInput.FromOptions(options);
        BatSettings settings = BatSettings.Resolve(options, system, terminal, themes, invocation.Error);
        if (options.ListLanguages)
        {
            settings = WithAssets(settings, options);
            return PrintInputs([BatInput.FromText(ListLanguages(settings))], settings with { Components = StyleComponent.None }, options.SetTerminalTitle);
        }

        if (options.ListThemes)
        {
            return new BatThemeListing(system, invocation, themes).Print(options, WithAssets(settings, options));
        }

        return RunListing(options) ?? PrintInputs(inputs, WithAssets(settings, options), options.SetTerminalTitle);
    }

    private BatSettings WithAssets(BatSettings settings, BatOptions options) =>
        settings.With(BatAssets.Load(system, !options.NoCustomAssets, invocation.Error), options, system);

    // main.rs's run_controller: the title goes to standard output itself, before any pager starts and even when no file
    // exists. No pager is started when none of the files exists.
    private int PrintInputs(IReadOnlyList<BatInput> inputs, BatSettings settings, bool setsTerminalTitle)
    {
        if (setsTerminalTitle && settings.Paging.Mode != BatPagingMode.Never)
        {
            system.Terminal.EnableEscapes(invocation.Output);
            invocation.Output.Write(TerminalTitle.EscapeSequence(inputs));
            invocation.Output.Flush();
        }

        bool anyExists = inputs.Any(input => input.FilePath is null || system.Files.Exists(input.FilePath));
        BatPaging paging = anyExists ? settings.Paging : settings.Paging with { Mode = BatPagingMode.Never };
        return new PagedOutput(system, invocation).Print(
            paging,
            settings.Coloured,
            (target, stopsAtFirstError) => new BatController(settings, system, target, stopsAtFirstError).Run(inputs) ? 0 : 1);
    }

    // The options that print a path, a text or write the config file, in the order main.rs tries them.
    private int? RunListing(BatOptions options) => RunConfigFileOption(options) ?? options switch
    {
        { ConfigDir: true } => Write(system.ConfigDirectory + "\n"),
        { CacheDir: true } => Write(system.CacheDirectory + "\n"),
        { Acknowledgements: true } => Write(BatAcknowledgements.Text),
        _ => null,
    };

    private int? RunConfigFileOption(BatOptions options) => options switch
    {
        { ConfigFile: true } => Write(system.ConfigFile + "\n"),
        { GenerateConfigFile: true } => GenerateConfigFile(),
        _ => null,
    };

    private int GenerateConfigFile()
    {
        new ConfigFileGenerator(system, invocation).Generate();
        return 0;
    }

    private static string ListLanguages(BatSettings settings) => settings.LoopThrough
        ? LanguageList.Format(settings.Assets.Catalogue, settings.Mapping.Rules)
        : BatLanguageTable.Format(LanguageList.FindLanguages(settings.Assets.Catalogue, settings.Mapping.Rules), settings.TerminalWidth, settings.Coloured);

    private int Write(string text)
    {
        invocation.Output.Write(text);
        return 0;
    }
}
