namespace Snip.Fzf.Actions.Commands;

/// <summary><c>reload-sync(CMD)</c>: replaces the candidates with a command's output once the command has ended.</summary>
internal sealed class FzfReloadSyncAction() : FzfReloadingAction("reload-sync", isSync: true);
