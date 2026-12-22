using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Finder.Execution;

/// <summary>
/// The <c>reload</c> or <c>reload-sync</c> bound to <c>start</c>. fzf 0.76.0 takes it out of the bindings and reads the candidates
/// from its command in place of standard input or its list of files (<c>extractReloadOnStart</c> in <c>src/options.go</c>, MIT).
/// </summary>
/// <param name="Bindings">The bindings without it.</param>
/// <param name="Command">The command as written, the last one when there are more, or <see langword="null"/> when none is bound.</param>
public sealed record FzfStartReload(FzfBindings Bindings, string? Command)
{
    /// <summary>Takes the command out of the bindings.</summary>
    /// <param name="bindings">The bindings.</param>
    /// <returns>The rest, and the command.</returns>
    public static FzfStartReload TakeFrom(FzfBindings bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        string? command = OnStart(bindings).LastOrDefault(IsReload)?.Argument;
        FzfBinding[] rest = [.. bindings.Bindings.Select(binding => binding.Trigger == FzfTriggerEvents.Start
            ? binding with { Actions = [.. binding.Actions.Where(action => !IsReload(action))] }
            : binding)];
        return new FzfStartReload(bindings with { Bindings = rest }, string.IsNullOrEmpty(command) ? null : command);
    }

    /// <summary>Whether <c>start</c> decides what the candidates are, by a reload or a <c>transform</c>; fzf then does not take them for file paths.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool DecidesCandidates(FzfOptions options) =>
        OnStart(FzfBindings.From(options)).Any(action => IsReload(action) || action.Name == "transform");

    private static IEnumerable<FzfBoundAction> OnStart(FzfBindings bindings) =>
        bindings.Bindings.Where(binding => binding.Trigger == FzfTriggerEvents.Start).SelectMany(binding => binding.Actions);

    private static bool IsReload(FzfBoundAction action) => action.Name is "reload" or "reload-sync";
}
