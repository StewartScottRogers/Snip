namespace Snip.Fzf.Actions.Commands;

/// <summary><c>reload(CMD)</c>: replaces the candidates with a command's output as it arrives.</summary>
internal sealed class FzfReloadAction() : FzfReloadingAction("reload", isSync: false);
