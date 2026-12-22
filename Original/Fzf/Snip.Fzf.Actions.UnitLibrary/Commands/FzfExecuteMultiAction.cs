namespace Snip.Fzf.Actions.Commands;

/// <summary>
/// <c>execute-multi(CMD)</c>, which fzf keeps for old bindings: <c>execute</c> with every item placeholder reading the
/// marked items (measured: with <c>a</c> and <c>b</c> marked, <c>{}</c> gives <c>a b</c>).
/// </summary>
internal sealed class FzfExecuteMultiAction() : FzfExecutingAction("execute-multi", isSilent: false, forcePlus: true);
