using Snip.Fzf.Actions.Transform;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Finder.Settings;

/// <summary>What a command needs of the finder, reduced to the query.</summary>
internal sealed class CommandServices : FzfFinderPart, IFzfPlaceholderState, IFzfChildEnvironmentSource
{
    private FzfFinderSession session = null!;

    public string Query => session.Query.Query;

    public string Prompt => string.Empty;

    public string LastActionName => string.Empty;

    public IFzfPlaceholderItem? CurrentItem => null;

    public IReadOnlyList<IFzfPlaceholderItem> SelectedItems => [];

    public IReadOnlyList<IFzfPlaceholderItem> MatchedItems => [];

    public override void Attach(FzfFinderSession session)
    {
        this.session = session;
        FzfShell shell = FzfShell.Choose(FzfPlatform.Unix, "sh", string.Empty);
        session.Services.Provide(shell);
        session.Services.Provide(session.Request.ProcessRunner);
        session.Services.Provide(new FzfPlaceholderExpander(new FzfPlaceholderSettings(shell, FzfPlaceholderDelimiter.Awk, false, "\n"), new SystemTemporaryFileStore()));
        session.Services.Provide<IFzfPlaceholderState>(this);
        session.Services.Provide<IFzfChildEnvironmentSource>(this);
    }

    public FzfEnvironmentState ReadEnvironmentState() => new() { Query = Query };
}
