namespace Snip.Fzf.Options;

[TestClass]
public sealed class FzfBindingChecksTests
{
    /// <summary>Every action fzf 0.76.0's --man lists, with a sample argument; the pinned fzf accepts each one bound to a key.</summary>
    private static readonly string[] DocumentedActions =
    [
        "abort",
        "accept",
        "accept-non-empty",
        "accept-or-print-query",
        "backward-char",
        "backward-delete-char",
        "backward-delete-char/eof",
        "backward-kill-subword",
        "backward-kill-word",
        "backward-subword",
        "backward-word",
        "become(x)",
        "beginning-of-line",
        "bell",
        "best",
        "bg-cancel",
        "cancel",
        "change-border-label(x)",
        "change-ghost(x)",
        "change-header(x)",
        "change-header-label(x)",
        "change-header-lines(1)",
        "change-info-command(x)",
        "change-input-label(x)",
        "change-list-label(x)",
        "change-multi",
        "change-multi(x)",
        "change-nth(x)",
        "change-pointer(x)",
        "change-preview(x)",
        "change-preview-label(x)",
        "change-preview-window(up)",
        "change-prompt(x)",
        "change-query(x)",
        "change-with-nth(x)",
        "clear-multi",
        "clear-query",
        "clear-screen",
        "close",
        "delete-char",
        "delete-char/eof",
        "deselect",
        "deselect-all",
        "disable-raw",
        "disable-search",
        "down",
        "down-match",
        "down-selected",
        "enable-raw",
        "enable-search",
        "end-of-line",
        "exclude",
        "exclude-multi",
        "execute(x)",
        "execute-silent(x)",
        "first",
        "forward-char",
        "forward-subword",
        "forward-word",
        "half-page-down",
        "half-page-up",
        "hide-header",
        "hide-input",
        "hide-preview",
        "ignore",
        "jump",
        "kill-line",
        "kill-subword",
        "kill-word",
        "last",
        "next-history",
        "next-selected",
        "offset-down",
        "offset-middle",
        "offset-up",
        "page-down",
        "page-up",
        "pos(x)",
        "prev-history",
        "prev-selected",
        "preview(x)",
        "preview-bottom",
        "preview-down",
        "preview-half-page-down",
        "preview-half-page-up",
        "preview-page-down",
        "preview-page-up",
        "preview-top",
        "preview-up",
        "print(x)",
        "put",
        "put(x)",
        "rebind(a)",
        "refresh-preview",
        "reload(x)",
        "reload-sync(x)",
        "replace-query",
        "search(x)",
        "select",
        "select-all",
        "show-header",
        "show-input",
        "show-preview",
        "toggle",
        "toggle-all",
        "toggle-header",
        "toggle-hscroll",
        "toggle-in",
        "toggle-input",
        "toggle-multi-line",
        "toggle-out",
        "toggle-preview",
        "toggle-preview-wrap",
        "toggle-preview-wrap-word",
        "toggle-raw",
        "toggle-search",
        "toggle-sort",
        "toggle-track",
        "toggle-track-current",
        "toggle-wrap",
        "toggle-wrap-word",
        "toggle-zoom",
        "track-current",
        "transform(x)",
        "transform-border-label(x)",
        "transform-ghost(x)",
        "transform-header(x)",
        "transform-header-label(x)",
        "transform-header-lines(x)",
        "transform-info-command(x)",
        "transform-input-label(x)",
        "transform-list-label(x)",
        "transform-nth(x)",
        "transform-pointer(x)",
        "transform-preview-label(x)",
        "transform-prompt(x)",
        "transform-query(x)",
        "transform-search(x)",
        "transform-with-nth(x)",
        "trigger(x)",
        "unbind(a)",
        "unix-line-discard",
        "unix-word-rubout",
        "untrack-current",
        "up",
        "up-match",
        "up-selected",
        "wait",
        "yank",
        "toggle-bind(a)",
    ];

    /// <summary>Actions fzf 0.76.0's source takes that its --man does not list by these names.</summary>
    private static readonly string[] UndocumentedActions =
    [
        "execute-multi(x)", "bg-transform(x)", "bg-transform-query(x)", "bg-transform-border-label(x)", "transform-footer(x)",
        "change-footer(x)", "change-footer-label(x)", "transform-footer-label(x)", "bg-transform-footer-label(x)",
        "track", "line-discard", "word-rubout", "clear-selection", "top", "previous-history", "toggle-up", "toggle-down",
    ];

    [TestMethod]
    public void CheckBinding_EveryDocumentedAction_IsAccepted()
    {
        foreach (string action in DocumentedActions.Concat(UndocumentedActions))
        {
            string binding = FzfBindingChecks.CheckBinding("a:" + action);

            Assert.AreEqual("a:" + action, binding);
        }
    }

    [TestMethod]
    [DataRow("a:put")]
    [DataRow("space:put")]
    [DataRow("a:execute(ls)+abort")]
    [DataRow("a:execute:ls+abort")]
    [DataRow("a:+accept")]
    [DataRow("::accept,,:abort,+:accept")]
    [DataRow("a:ACCEPT+Toggle-Down")]
    [DataRow("start:reload(ls)+transform-query[x]")]
    [DataRow("a:change-multi(3)")]
    [DataRow("a:bg-transform-search@x@")]
    [DataRow("a,b:accept")]
    [DataRow("a:reload:ls+x,b:abort")]
    [DataRow("a:preview{cat {}},b:change-preview-window(up|down,50%)")]
    [DataRow("a:put1:execute:x")]
    [DataRow("alt-,:abort")]
    public void CheckBinding_ValidBinding_IsGivenBack(string value)
    {
        string binding = FzfBindingChecks.CheckBinding(value);

        Assert.AreEqual(value, binding);
    }

    [TestMethod]
    [DataRow("unsupported key: zz", "zz:accept")]
    [DataRow("unknown action: b", "a:b,c")]
    [DataRow("unknown action: ", "a:accept+")]
    [DataRow("key name required", ":accept")]
    [DataRow("bind action not specified: a, b", "a,b")]
    [DataRow("bind action not specified: bad", "bad")]
    [DataRow("unable to put non-printable character", "ctrl-a:put")]
    [DataRow("unsupported key: zz", "a:unbind(zz)")]
    [DataRow("unbind target required", "a:unbind()")]
    [DataRow("Rebind target required", "a:Rebind()")]
    [DataRow("invalid preview window option: zz", "a:change-preview-window(up|zz)")]
    [DataRow("unknown action: accept:preview(ls)", "a:accept:preview(ls)")]
    [DataRow("unknown action: change-search(x)", "a:change-search(x)")]
    [DataRow("unknown action: execute", "a:execute")]
    [DataRow("unknown action: execute(ls", "a:execute(ls")]
    [DataRow("unknown action: toggle-bind", "a:toggle-bind")]
    public void CheckBinding_InvalidBinding_GivesFzfMessage(string message, string value)
    {
        FzfOptionsException error = Assert.ThrowsExactly<FzfOptionsException>(() => FzfBindingChecks.CheckBinding(value));

        Assert.AreEqual(message, error.Message);
    }
}
