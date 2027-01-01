using Snip.Fzf.Actions.Display;
using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Mouse;
using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Actions.Transform;
using Snip.Fzf.Filter;
using Snip.Fzf.Finder.Execution;
using Snip.Fzf.Finder.Output;
using Snip.Fzf.Finder.Preview;
using Snip.Fzf.Finder.Settings;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Process.Templates;
using Snip.Fzf.Query;
using Snip.Fzf.Session.Editing;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Finder.Loop;

/// <summary>
/// One run of the finder: its state, and the services the actions ask for. A <see cref="FzfFinderPart"/> replaces or adds
/// services in <see cref="Services"/> and reaches everything else from here.
/// </summary>
internal sealed class FzfFinderSession : IDisposable
{
    /// <summary>Builds the state the request's options ask for and attaches its parts.</summary>
    /// <param name="request">The request.</param>
    public FzfFinderSession(FzfFinderRequest request)
    {
        Request = request;
        Commands = new FzfWaitedProcesses(request.ProcessRunner);
        Activity = new FzfFinderActivity(request.TimeProvider, request.IsWindows);
        FzfStartReload startReload = FzfStartReload.TakeFrom(FzfBindings.From(Options));
        Bindings = startReload.Bindings;
        StartCommand = startReload.Command;
        OpenCandidatesAsync = _ => ValueTask.FromResult(request.Candidates);
        FzfQuerySettings querySettings = FzfQuerySettings.From(Options);
        Selection = new FzfSelection(SelectionSettingsOf(Options, querySettings.Delimiter));
        FzfFinderLook look = FzfFinderLook.From(Options, request);
        Display = new FzfFinderDisplay(Selection, look);
        Screen = new FzfFinderScreen(request.Terminal, FzfFinderScreenSettings.From(Options, look.Layout.IsFullscreen, request.ReadEnvironmentVariable("TERM_PROGRAM")), request.TimeProvider);
        Ending = new FzfFinderEnding(new FzfSelectionWriter(request.Output, Options));
        Query = new FzfFinderQuery(EditorOf(Options), Selection, Display, Ending, () => Search!.IsPending);
        Candidates = new FzfCandidates(FzfFilterSettings.From(Options));
        List = new FzfFinderList(Candidates, Display);
        Search = new FzfFinderSearch(new FzfMatcher(querySettings, request.SearchScheduler), Candidates, Query.SearchInput, Work)
        {
            IsSorted = Options.Sort,
            IsSearchPaused = Options.Disabled,
            Nth = Options.Nth,
        };
        FzfKeymap keymap = FzfKeymap.Build(Bindings, new FzfKeymapSettings(request.IsWindows, HasHistory: FzfInteractiveOptions.ValueOf(Options, "history", "no-history") is not null, EmitsResizeEvents: false));
        Dispatcher = new FzfActionDispatcher(keymap, FzfActionRegistry.BuiltIn(), Services);
        ProvideServices(look);
        ProvideCommandServices(querySettings.Delimiter);
        Rounds = new FzfFinderRounds(this);
        Reader = new FzfTerminalReader(request.Terminal, Work, Rounds.HandleAsync);
        Feed = new FzfCandidateFeed(Candidates, Work, request.TimeProvider, Rounds.ShowCandidatesAsync);
        foreach (FzfFinderPart part in request.Parts)
        {
            part.Attach(this);
        }
    }

    /// <summary>Gets what the finder runs on.</summary>
    public FzfFinderRequest Request { get; }

    /// <summary>Gets the parsed options.</summary>
    public FzfOptions Options => Request.Options;

    /// <summary>Gets the typed <c>--bind</c> and <c>--expect</c> values, without a <c>reload</c> bound to <c>start</c>.</summary>
    public FzfBindings Bindings { get; }

    /// <summary>Gets the command of the <c>reload</c> bound to <c>start</c>, which gives the first candidates in place of the request's, or <see langword="null"/>.</summary>
    public string? StartCommand { get; }

    /// <summary>Gets or sets what opens the first candidates: the request's, unless a part opens others.</summary>
    public Func<CancellationToken, ValueTask<IFzfCandidateSource>> OpenCandidatesAsync { get; set; }

    /// <summary>Gets the services the actions ask for.</summary>
    public FzfActionContext Services { get; } = new();

    /// <summary>Gets the loop's queue.</summary>
    public FzfFinderWork Work { get; } = new();

    /// <summary>Gets the candidates.</summary>
    public FzfCandidates Candidates { get; }

    /// <summary>Gets what reads the candidates.</summary>
    public FzfCandidateFeed Feed { get; }

    /// <summary>Gets the background search.</summary>
    public FzfFinderSearch Search { get; }

    /// <summary>Gets the results, cursor and marks.</summary>
    public FzfSelection Selection { get; }

    /// <summary>Gets what the list holds: the matches, or every item under <c>--raw</c>.</summary>
    public FzfFinderList List { get; }

    /// <summary>Gets the query.</summary>
    public FzfFinderQuery Query { get; }

    /// <summary>Gets the last key and when it was pressed.</summary>
    public FzfFinderActivity Activity { get; }

    /// <summary>Gets the jump mode.</summary>
    public FzfJumpState Jump { get; } = new();

    /// <summary>Gets the look, size and layout.</summary>
    public FzfFinderDisplay Display { get; }

    /// <summary>Gets the terminal's screen.</summary>
    public FzfFinderScreen Screen { get; }

    /// <summary>Gets what runs the commands the finder waits for.</summary>
    public FzfWaitedProcesses Commands { get; }

    /// <summary>Gets how the finder ends.</summary>
    public FzfFinderEnding Ending { get; }

    /// <summary>Gets what runs the actions bound to keys and events.</summary>
    public FzfActionDispatcher Dispatcher { get; }

    /// <summary>Gets what the finder does with keys, events, candidates and results.</summary>
    public FzfFinderRounds Rounds { get; }

    /// <summary>Gets what reads the terminal.</summary>
    public FzfTerminalReader Reader { get; }

    /// <summary>Gives the terminal and a screen of its own to something else, such as the command of <c>execute</c>, and takes them back after, whatever happens.</summary>
    /// <param name="use">What uses the terminal.</param>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when the finder has the terminal again; the next frame is drawn whole.</returns>
    public ValueTask LendTerminalAsync(Func<CancellationToken, ValueTask> use, CancellationToken cancellationToken) =>
        LendAsync(use, leavesScreen: true, cancellationToken);

    /// <summary>Leaves raw mode while something runs, without a change to the screen, and takes the terminal back after.</summary>
    /// <param name="use">What runs meanwhile.</param>
    /// <param name="cancellationToken">Cancelled when the finder is interrupted.</param>
    /// <returns>A task that ends when the finder has the terminal again; the next frame is drawn whole.</returns>
    public ValueTask LendTerminalKeepingScreenAsync(Func<CancellationToken, ValueTask> use, CancellationToken cancellationToken) =>
        LendAsync(use, leavesScreen: false, cancellationToken);

    /// <inheritdoc/>
    public void Dispose() => Feed.Dispose();

    private static async Task UseAsync(Func<CancellationToken, ValueTask> use, CancellationToken cancellationToken) => await use(cancellationToken);

    private async ValueTask LendAsync(Func<CancellationToken, ValueTask> use, bool leavesScreen, CancellationToken cancellationToken)
    {
        // What start is bound to runs before the first read.
        bool wasReading = Reader.IsReading;
        await Reader.StopAsync();
        await Screen.PauseAsync(leavesScreen);
        Task lent = UseAsync(use, cancellationToken);
        await lent.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await Screen.ResumeAsync();
        await lent;
        Display.Fit(Request.Terminal.Size);
        Display.IsDrawPending = true;
        if (wasReading)
        {
            Reader.Start([]);
        }
    }

    private static FzfSelectionSettings SelectionSettingsOf(FzfOptions options, FzfFieldDelimiter delimiter) => new()
    {
        Multi = options.Multi ?? 0,
        Track = FzfInteractiveOptions.IsOn(options, "track", "no-track", defaultValue: false),
        IdNth = FzfInteractiveOptions.ValueOf(options, "id-nth", "no-id-nth") is string fields ? FzfFieldExpressions.ParseRanges(fields) : [],
        Delimiter = delimiter,
        Ansi = options.Ansi,
    };

    private static FzfQueryEditor EditorOf(FzfOptions options) => new(
        (options.Query ?? string.Empty).Replace('\t', ' '),
        FzfInteractiveOptions.IsOn(options, "filepath-word", "no-filepath-word", defaultValue: false));

    private void ProvideServices(FzfFinderLook look)
    {
        Services.Provide(Selection);
        Services.Provide(Query.Editor);
        Services.Provide(Jump);
        Services.Provide(look.Movement);
        Services.Provide<IFzfDispatchState>(Query);
        Services.Provide<IFzfQueryService>(Query);
        Services.Provide<IFzfExitRequests>(Query);
        Services.Provide<IFzfPrintQueue>(Ending);
        Services.Provide<IFzfListViewport>(Display);
        Services.Provide<IFzfListLayout>(Display);
        Services.Provide<IFzfInputSwitch>(Display);
        Services.Provide<IFzfPreviewWindowSwitch>(Display);
        Services.Provide<IFzfRawList>(List);
        Services.Provide<IFzfRawSwitch>(List);
        Services.Provide<IFzfSearchSwitches>(Search);
        Services.Provide<IFzfSourceProgress>(Candidates);
        Services.Provide<IFzfItemExclusion>(new FzfExclusionSearch(Candidates, Search));
    }

    // What every command an action or the preview runs needs, whichever part runs it.
    private void ProvideCommandServices(FzfFieldDelimiter delimiter)
    {
        FzfShell shell = FzfShell.Choose(
            Request.IsWindows ? FzfPlatform.Windows : FzfPlatform.Unix,
            Request.ReadEnvironmentVariable("SHELL"),
            Options.InteractiveSettings.GetValueOrDefault("with-shell") ?? string.Empty);
        FzfPlaceholderSettings placeholders = new(shell, PlaceholderDelimiterOf(delimiter), Options.Ansi, Options.Print0 ? "\0" : "\n");
        Services.Provide<IFzfProcessRunner>(Commands);
        Services.Provide(shell);
        Services.Provide(new FzfPlaceholderExpander(placeholders, Request.TemporaryFiles));
        Services.Provide<IFzfPlaceholderState>(new FzfFinderPlaceholderState(this));
        Services.Provide<IFzfChildEnvironmentSource>(new FzfFinderChildEnvironment(this));
        Services.Provide<IFzfSettingsService>(new FzfRunTimeSettings(this));
        Services.Provide(new FzfSectionClicks());
        Services.Provide(new FzfPreviewPane(this));
    }

    private static FzfPlaceholderDelimiter PlaceholderDelimiterOf(FzfFieldDelimiter delimiter)
    {
        if (delimiter.Pattern is not null)
        {
            return FzfPlaceholderDelimiter.OfPattern(delimiter.Pattern);
        }

        return delimiter.Literal is null ? FzfPlaceholderDelimiter.Awk : FzfPlaceholderDelimiter.OfLiteral(delimiter.Literal);
    }
}
