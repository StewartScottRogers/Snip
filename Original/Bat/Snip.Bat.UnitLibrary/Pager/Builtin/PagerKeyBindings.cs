namespace Snip.Bat.Pager.Builtin;

/// <summary>minus's default key bindings (<c>generate_default_bindings</c>, src/input/mod.rs) and the Home and End bat adds
/// (src/output.rs). Each action gets the number typed before the key, or <see langword="null"/>.</summary>
internal static class PagerKeyBindings
{
    private const int WheelRows = 5;

    private static readonly Dictionary<PagerKey, Action<PagerView, int?>> Bindings = Build();

    /// <summary>What a key does.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The action, or <see langword="null"/> for a key that does nothing.</returns>
    public static Action<PagerView, int?>? Find(PagerKey key) => Bindings.GetValueOrDefault(key);

    private static Dictionary<PagerKey, Action<PagerView, int?>> Build()
    {
        Dictionary<PagerKey, Action<PagerView, int?>> bindings = [];
        BindSteps(bindings);
        BindSideways(bindings);
        BindPages(bindings);
        BindWheel(bindings);
        BindJumps(bindings);
        BindModes(bindings);
        BindSearch(bindings);
        return bindings;
    }

    private static void BindSteps(Dictionary<PagerKey, Action<PagerView, int?>> bindings)
    {
        Bind(bindings, (view, _) => view.Quit(), PagerKey.Typed('q'), PagerKey.Ctrl('c'));
        Bind(bindings, Counted((view, count) => view.ScrollBy(-(long)count)), Key(PagerKeyCode.Up), PagerKey.Typed('k'));
        Bind(bindings, Counted((view, count) => view.ScrollBy(count)), Key(PagerKeyCode.Down), PagerKey.Typed('j'));
        Bind(bindings, Counted((view, count) => view.DismissMessageOrScrollBy(count)), Key(PagerKeyCode.Enter));
    }

    private static void BindSideways(Dictionary<PagerKey, Action<PagerView, int?>> bindings)
    {
        Bind(bindings, Counted((view, count) => view.ScrollSideways(-(long)count)), PagerKey.Typed('h'), Key(PagerKeyCode.Left));
        Bind(bindings, Counted((view, count) => view.ScrollSideways(count)), PagerKey.Typed('l'), Key(PagerKeyCode.Right));
    }

    private static void BindPages(Dictionary<PagerKey, Action<PagerView, int?>> bindings)
    {
        Bind(bindings, (view, _) => view.ScrollBy(-(view.Height / 2)), PagerKey.Typed('u'), PagerKey.Ctrl('u'));
        Bind(bindings, (view, _) => view.ScrollBy(view.Height / 2), PagerKey.Typed('d'), PagerKey.Ctrl('d'));
        Bind(bindings, (view, _) => view.ScrollBy(-(view.Height - 1)), Key(PagerKeyCode.PageUp));
        Bind(bindings, (view, _) => view.ScrollBy(view.Height - 1), Key(PagerKeyCode.PageDown), PagerKey.Typed(' '));
    }

    private static void BindWheel(Dictionary<PagerKey, Action<PagerView, int?>> bindings)
    {
        Bind(bindings, (view, _) => view.ScrollBy(-WheelRows), Key(PagerKeyCode.WheelUp));
        Bind(bindings, (view, _) => view.ScrollBy(WheelRows), Key(PagerKeyCode.WheelDown));
    }

    private static void BindJumps(Dictionary<PagerKey, Action<PagerView, int?>> bindings)
    {
        Bind(bindings, (view, _) => view.ScrollTo(0), PagerKey.Typed('g'), Key(PagerKeyCode.Home));
        Bind(bindings, (view, _) => view.GoToEnd(), Key(PagerKeyCode.End));
        Bind(bindings, (view, line) => view.GoToLine(line), PagerKey.Typed('G'));
    }

    private static void BindModes(Dictionary<PagerKey, Action<PagerView, int?>> bindings)
    {
        Bind(bindings, (view, _) => view.ToggleFollow(), PagerKey.Ctrl('f'));
        Bind(bindings, (view, _) => view.ToggleLineNumbers(), PagerKey.Ctrl('l'));
        Bind(bindings, (view, _) => view.ToggleWrapping(), PagerKey.Ctrl('h'));
    }

    private static void BindSearch(Dictionary<PagerKey, Action<PagerView, int?>> bindings)
    {
        Bind(bindings, (view, _) => view.OpenSearchPrompt(false), PagerKey.Typed('/'));
        Bind(bindings, (view, _) => view.OpenSearchPrompt(true), PagerKey.Typed('?'));
        Bind(bindings, Counted((view, count) => view.GoToMatch(false, count)), PagerKey.Typed('n'));
        Bind(bindings, Counted((view, count) => view.GoToMatch(true, count)), PagerKey.Typed('p'), PagerKey.Typed('N'));
    }

    private static void Bind(Dictionary<PagerKey, Action<PagerView, int?>> bindings, Action<PagerView, int?> action, params PagerKey[] keys) =>
        Array.ForEach(keys, key => bindings.Add(key, action));

    // An action that does its step once when no number was typed.
    private static Action<PagerView, int?> Counted(Action<PagerView, int> action) => (view, count) => action(view, count ?? 1);

    private static PagerKey Key(PagerKeyCode code) => new(code);
}
