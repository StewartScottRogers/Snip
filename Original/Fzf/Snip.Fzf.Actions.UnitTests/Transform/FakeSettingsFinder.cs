using System.Text;
using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Filter;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Process.Templates;
using Snip.Fzf.Session.Items;

namespace Snip.Fzf.Actions.Transform;

/// <summary>The finder's services the transform group asks for, over plain properties; its environment carries the prompt and query.</summary>
internal sealed class FakeSettingsFinder(FakeQueryService query) : IFzfSettingsService, IFzfChildEnvironmentSource, IFzfPlaceholderState, IFzfSearchSwitches, IFzfDispatchState, IFzfTemporaryFileStore
{
    public string Prompt { get; set; } = "> ";

    public IReadOnlyList<string> Header { get; set; } = ["old"];

    public IReadOnlyList<string> Footer { get; set; } = ["old"];

    public int HeaderLines { get; set; }

    public string Ghost { get; set; } = "old";

    public string Pointer { get; set; } = ">";

    public string InfoCommand { get; set; } = "old";

    public string Nth { get; set; } = string.Empty;

    public string InitialNth { get; set; } = string.Empty;

    public string WithNth { get; set; } = string.Empty;

    public string InitialWithNth { get; set; } = string.Empty;

    public string BorderLabel { get; set; } = "old";

    public string ListLabel { get; set; } = "old";

    public string InputLabel { get; set; } = "old";

    public string HeaderLabel { get; set; } = "old";

    public string FooterLabel { get; set; } = "old";

    public string PreviewLabel { get; set; } = "old";

    public string Query => query.Editor.Text;

    public string LastActionName => "start";

    public IFzfPlaceholderItem? CurrentItem { get; set; }

    public IReadOnlyList<IFzfPlaceholderItem> SelectedItems => [];

    public IReadOnlyList<IFzfPlaceholderItem> MatchedItems => [];

    public long MarksVersion => 0;

    public bool IsSorted { get; set; }

    public bool IsSearchPaused { get; set; }

    public int Searches { get; private set; }

    public List<string> DeletedFiles { get; } = [];

    public static FzfSessionItem Item(int index, string text) => FzfSessionItem.Create(index, Encoding.UTF8.GetBytes(text), new FzfFilterSettings());

    public void SearchAgain() => Searches++;

    public FzfEnvironmentState ReadEnvironmentState() => new() { Prompt = Prompt, Query = Query };

    public string Create(string content) => $"file:{content.Trim()}";

    public void Delete(string path) => DeletedFiles.Add(path);
}
