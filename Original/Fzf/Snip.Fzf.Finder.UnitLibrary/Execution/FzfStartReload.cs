using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Finder.Execution;

/// <summary>
/// The <c>reload</c> or <c>reload-sync</c> bound to <c>start</c>, taken out of the bindings, as fzf 0.76.0's
/// <c>extractReloadOnStart</c> does (<c>src/options.go</c>, MIT): its command is read in place of the first candidates.
/// </summary>
/// <param name="Bindings">The bindings without it.</param>
/// <param name="Command">The command, its placeholders still in it, or <see langword="null"/> when there is none.</param>
public sealed record FzfStartReload(FzfBindings Bindings, string? Command)
{
    /// <summary>Takes every reload out of what <c>start</c> is bound to; the last one counts.</summary>
    /// <param name="bindings">The bindings.</param>
    /// <returns>The command and the bindings left.</returns>
    public static FzfStartReload TakeFrom(FzfBindings bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        FzfBinding? start = bindings.Bindings.FirstOrDefault(binding => binding.Trigger == FzfBindingTrigger.Event("start"));
        return start is not null && start.Actions.LastOrDefault(IsReload) is FzfBoundAction reload
            ? new FzfStartReload(WithoutReloads(bindings, start), string.IsNullOrEmpty(reload.Argument) ? null : reload.Argument)
            : new FzfStartReload(bindings, null);
    }

    private static FzfBindings WithoutReloads(FzfBindings bindings, FzfBinding start)
    {
        FzfBinding rest = start with { Actions = [.. start.Actions.Where(action => !IsReload(action))] };
        return bindings with { Bindings = [.. bindings.Bindings.Select(binding => ReferenceEquals(binding, start) ? rest : binding)] };
    }

    private static bool IsReload(FzfBoundAction action) => action.Name is "reload" or "reload-sync";
}
