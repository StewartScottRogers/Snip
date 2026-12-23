using Snip.Bat.ColourSchemes;
using Snip.Bat.Decorations.Style;
using Snip.Bat.Options;
using Snip.Bat.Pager;
using Snip.Bat.Syntax.Selection.Catalogue;
using Snip.Command.Abstractions;

namespace Snip.Bat;

/// <summary>One run of bat after its command line parsed, translated from <c>run</c> in src/bin/bat/main.rs: the
/// information options first, then the inputs and settings, then a listing or the controller.</summary>
/// <param name="system">The environment.</param>
/// <param name="invocation">The standard streams.</param>
internal sealed class BatRun(BatSystem system, SnipInvocation invocation)
{
    private readonly BatThemeChoice themes = new(system, invocation);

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
            { Help: true } => null,
            _ => DiagnosticOrCompletion(options),
        };
        return text is not null ? Write(text) : options.Help ? PrintHelp(options) : null;
    }

    private string? DiagnosticOrCompletion(BatOptions options) => options.Diagnostic
        ? throw new BatNotYetPortedException("--diagnostic")
        : options.Completion is BatCompletionShell shell ? BatInformationTexts.Completion(shell, system.Windows) : null;

    private int PrintHelp(BatOptions options)
    {
        new BatHelp(system, invocation, themes).Print(options);
        return 0;
    }

    private int RunInputs(BatOptions options)
    {
        IReadOnlyList<BatInput> inputs = BatInput.FromOptions(options);
        BatSettings settings = BatSettings.Resolve(options, system, themes, invocation.Error);
        if (options.ListLanguages)
        {
            return PrintInputs([BatInput.FromText(ListLanguages(settings))], settings with { Components = StyleComponent.None }, options.SetTerminalTitle);
        }

        if (options.ListThemes)
        {
            return new BatThemeListing(system, invocation, themes).Print(options, settings);
        }

        return PathListing(options) is string path ? Write(path) : PrintInputs(inputs, settings, options.SetTerminalTitle);
    }

    // main.rs's run_controller: the title goes to standard output itself, before any pager starts and even when no file
    // exists. No pager is started when none of the files exists.
    private int PrintInputs(IReadOnlyList<BatInput> inputs, BatSettings settings, bool setsTerminalTitle)
    {
        if (setsTerminalTitle && settings.Paging.Mode != BatPagingMode.Never)
        {
            invocation.Output.Write(TerminalTitle.EscapeSequence(inputs));
            invocation.Output.Flush();
        }

        bool anyExists = inputs.Any(input => input.FilePath is null || system.Files.Exists(input.FilePath));
        BatPaging paging = anyExists ? settings.Paging : settings.Paging with { Mode = BatPagingMode.Never };
        return new PagedOutput(system, invocation).Print(
            paging,
            (target, stopsAtFirstError) => new BatController(settings, system, target, stopsAtFirstError).Run(inputs) ? 0 : 1);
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
        ? LanguageList.Format(BatSyntaxes.Catalogue, settings.Mapping.Rules)
        : throw new BatNotYetPortedException("--list-languages with decorations");

    private int Write(string text)
    {
        invocation.Output.Write(text);
        return 0;
    }
}
