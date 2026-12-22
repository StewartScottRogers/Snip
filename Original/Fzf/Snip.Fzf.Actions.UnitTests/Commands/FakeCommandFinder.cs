using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Commands;

/// <summary>The finder's side of the command actions: a list whose placeholders read what a test sets, recording what the actions asked for, one line each.</summary>
internal sealed class FakeCommandFinder : IFzfCommandRequests, IFzfPlaceholderState, IFzfDispatchState, IFzfTemporaryFileStore
{
    public List<string> Requests { get; } = [];

    public List<FzfReloadRequest> Reloads { get; } = [];

    public Dictionary<string, string> Files { get; } = [];

    public Func<FzfExecuteRequest, CancellationToken, ValueTask> WhileExecuting { get; set; } = (_, _) => ValueTask.CompletedTask;

    public string Query { get; set; } = string.Empty;

    public string Prompt => "> ";

    public string LastActionName => "up";

    public long MarksVersion => 0;

    public IFzfPlaceholderItem? CurrentItem { get; set; }

    public IReadOnlyList<IFzfPlaceholderItem> SelectedItems { get; set; } = [];

    public IReadOnlyList<IFzfPlaceholderItem> MatchedItems { get; set; } = [];

    /// <summary>Lists <paramref name="lines"/> with the cursor on the first; none for a query that matches nothing.</summary>
    public void List(params string[] lines)
    {
        MatchedItems = [.. lines.Select((line, index) => new Item(index, line))];
        CurrentItem = MatchedItems.Count > 0 ? MatchedItems[0] : null;
    }

    public async ValueTask ExecuteAsync(FzfExecuteRequest request, CancellationToken cancellationToken)
    {
        Requests.Add($"{(request.IsSilent ? "silent" : "terminal")}: {request.Command}");
        await WhileExecuting(request, cancellationToken);
    }

    public void RequestBecome(FzfBecomeRequest request) => Requests.Add($"become (query '{request.Query}'): {request.Command}");

    public void Reload(FzfReloadRequest request)
    {
        Reloads.Add(request);
        Requests.Add($"{(request.IsSync ? "reload at end" : "reload")}: {request.Command.Command}");
    }

    public void ForgetFailedReload() => Requests.Add("forget failure");

    public string Create(string content)
    {
        string path = $"file{Files.Count + 1}";
        Files.Add(path, content);
        return path;
    }

    public void Delete(string path) => Files.Remove(path);

    private sealed record Item(int Index, string Text) : IFzfPlaceholderItem
    {
        public string AsString(bool stripAnsi) => Text;
    }
}
