using System.Collections.Generic;
using System.Linq;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Options.Typed;

/// <summary>
/// <see cref="FzfBindings.From(FzfOptions)"/> returns fzf 0.76.0's keymap and expected keys as typed triggers and
/// action lists, translated from its <c>parseKeymap</c>, <c>parseActionList</c> and <c>parseKeyChords</c>. Measured on
/// the pinned fzf 0.76.0: <c>any-key</c> and <c>inactive-input</c> are not keys it knows (<c>unsupported key: any-key</c>,
/// exit 2), and <c>every(200)</c>, <c>start:reload(ls)</c> and <c>ctrl-a:+abort</c> are accepted.
/// </summary>
[TestClass]
public sealed class BindingTypedTests
{
    private static FzfOptions ParseOptions(params string[] arguments) => ParseWithDefaultOptions(null, arguments);

    private static FzfOptions ParseWithDefaultOptions(string? defaultOptions, params string[] arguments)
    {
        Dictionary<string, string> environment = defaultOptions is null ? [] : new() { [FzfOptionsParser.DefaultOptionsVariable] = defaultOptions };
        FzfOptionsParseResult result = FzfOptionsParser.Parse(
            arguments, name => environment.GetValueOrDefault(name), path => throw new AssertFailedException(path), _ => false);
        Assert.IsNull(result.ErrorMessage);
        return result.Options!;
    }

    private static string? ErrorOf(params string[] arguments) =>
        FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path), _ => false).ErrorMessage;

    private static FzfBinding SingleBinding(string expression, bool isWindows = false)
    {
        IReadOnlyList<FzfBinding> bindings = FzfBindings.From(ParseOptions("--bind", expression), isWindows).Bindings;
        Assert.HasCount(1, bindings);
        return bindings[0];
    }

    private static FzfBindingTrigger KeyTrigger(string key, bool isWindows = false) => SingleBinding(key + ":abort", isWindows).Trigger;

    private static FzfBoundAction Plain(string name) => new(name, null, FzfActionArgumentForm.None);

    [TestMethod]
    public void From_NoBindOrExpect_IsEmpty()
    {
        FzfBindings bindings = FzfBindings.From(ParseOptions());

        Assert.IsEmpty(bindings.Bindings);
        Assert.IsEmpty(bindings.Expect);
    }

    [TestMethod]
    public void From_ControlKeyWithTwoActions_GivesTheChordAndBothActionsInOrder()
    {
        FzfBinding binding = SingleBinding("ctrl-a:beginning-of-line+kill-line");

        Assert.AreEqual(FzfBindingTrigger.Key("ctrl-a"), binding.Trigger);
        CollectionAssert.AreEqual(new[] { Plain("beginning-of-line"), Plain("kill-line") }, binding.Actions.ToArray());
    }

    [TestMethod]
    public void From_ExecuteThenAbort_KeepsTheDelimitedArgumentAndTheNextAction()
    {
        FzfBinding binding = SingleBinding("enter:execute(echo {})+abort");

        Assert.AreEqual(FzfBindingTrigger.Key("enter"), binding.Trigger);
        CollectionAssert.AreEqual(
            new[] { new FzfBoundAction("execute", "echo {}", FzfActionArgumentForm.Delimited), Plain("abort") },
            binding.Actions.ToArray());
    }

    [TestMethod]
    public void From_TwoKeysBeforeOneColon_BindsBothToTheActions()
    {
        IReadOnlyList<FzfBinding> bindings = FzfBindings.From(ParseOptions("--bind", "alt-j,alt-k:down"), false).Bindings;

        CollectionAssert.AreEqual(
            new[] { FzfBindingTrigger.Key("alt-j"), FzfBindingTrigger.Key("alt-k") },
            bindings.Select(binding => binding.Trigger).ToArray());
        Assert.IsTrue(bindings.All(binding => binding.Actions.SequenceEqual([Plain("down")])));
    }

    [TestMethod]
    public void From_ChangeEvent_GivesAnEventTrigger()
    {
        FzfBinding binding = SingleBinding("change:first");

        Assert.AreEqual(new FzfBindingTrigger(FzfBindingTriggerKind.Event, "change", TimeSpan.Zero), binding.Trigger);
        CollectionAssert.AreEqual(new[] { Plain("first") }, binding.Actions.ToArray());
    }

    [TestMethod]
    [DataRow("start:reload(ls)", "ls")]
    [DataRow("start:reload(ls (sub)dir)", "ls (sub)dir")]
    [DataRow("start:reload(echo a+b)", "echo a+b")]
    [DataRow("start:reload[ls (x)]", "ls (x)")]
    public void From_StartReload_KeepsTheArgumentInsideItsDelimiters(string expression, string argument)
    {
        FzfBinding binding = SingleBinding(expression);

        Assert.AreEqual(FzfBindingTrigger.Event("start"), binding.Trigger);
        CollectionAssert.AreEqual(new[] { new FzfBoundAction("reload", argument, FzfActionArgumentForm.Delimited) }, binding.Actions.ToArray());
    }

    [TestMethod]
    public void From_ParenInsideArgumentFollowedByAction_EndsTheArgumentAtTheParenBeforePlus()
    {
        FzfBinding binding = SingleBinding("start:reload(ls (a)b)+first");

        CollectionAssert.AreEqual(
            new[] { new FzfBoundAction("reload", "ls (a)b", FzfActionArgumentForm.Delimited), Plain("first") },
            binding.Actions.ToArray());
    }

    [TestMethod]
    public void From_ColonArgument_RunsToTheEndAndKeepsItsCase()
    {
        FzfBinding binding = SingleBinding("ctrl-e:EXECUTE:vim {}+x,y");

        CollectionAssert.AreEqual(new[] { new FzfBoundAction("execute", "vim {}+x,y", FzfActionArgumentForm.Colon) }, binding.Actions.ToArray());
    }

    [TestMethod]
    public void From_AnyKey_IsRejectedAsTheUpstreamRejectsIt()
    {
        Assert.AreEqual("unsupported key: any-key", ErrorOf("--bind", "any-key:ignore"));
    }

    [TestMethod]
    [DataRow("every(200)", 200_000)]
    [DataRow("every(0.2)", 200)]
    [DataRow("every(0.0001)", 10)]
    [DataRow("EVERY( 1.5 )", 1500)]
    public void From_Every_GivesATimerWithItsIntervalInMilliseconds(string trigger, int milliseconds)
    {
        FzfBinding binding = SingleBinding(trigger + ":refresh-preview");

        Assert.AreEqual(FzfBindingTrigger.Every(TimeSpan.FromMilliseconds(milliseconds)), binding.Trigger);
        Assert.AreEqual(FzfBindingTriggerKind.Every, binding.Trigger.Kind);
        CollectionAssert.AreEqual(new[] { Plain("refresh-preview") }, binding.Actions.ToArray());
    }

    [TestMethod]
    public void From_EveryWithTheSameRoundedInterval_IsOneTrigger()
    {
        IReadOnlyList<FzfBinding> bindings = FzfBindings.From(ParseOptions("--bind", "every(0.2):up", "--bind", "every(0.2000):down"), false).Bindings;

        Assert.HasCount(1, bindings);
        CollectionAssert.AreEqual(new[] { Plain("down") }, bindings[0].Actions.ToArray());
    }

    [TestMethod]
    public void From_TriggerBoundTwice_LaterBindingWinsAndKeepsItsFirstPlace()
    {
        FzfOptions options = ParseOptions("--bind", "ctrl-a:up", "--bind", "ctrl-b:down", "--bind", "ctrl-a:first,ctrl-a:last");

        IReadOnlyList<FzfBinding> bindings = FzfBindings.From(options, false).Bindings;

        CollectionAssert.AreEqual(
            new[] { new FzfBinding(FzfBindingTrigger.Key("ctrl-a"), [Plain("last")]), new FzfBinding(FzfBindingTrigger.Key("ctrl-b"), [Plain("down")]) },
            bindings.ToArray(),
            new BindingComparer());
    }

    [TestMethod]
    public void From_DefaultOptionsBindingOverriddenOnTheCommandLine_KeepsTheCommandLines()
    {
        FzfOptions options = ParseWithDefaultOptions("--bind=ctrl-a:up", "--bind", "ctrl-a:down");

        FzfBinding binding = FzfBindings.From(options, false).Bindings.Single();

        CollectionAssert.AreEqual(new[] { Plain("down") }, binding.Actions.ToArray());
    }

    [TestMethod]
    public void From_ActionListStartingWithPlus_AppendsToTheEarlierActions()
    {
        FzfOptions options = ParseOptions("--bind", "ctrl-a:up+down", "--bind", "ctrl-a:+first");

        FzfBinding binding = FzfBindings.From(options, false).Bindings.Single();

        CollectionAssert.AreEqual(new[] { Plain("up"), Plain("down"), Plain("first") }, binding.Actions.ToArray());
    }

    [TestMethod]
    public void From_ActionListStartingWithPlusOnANewTrigger_HasOnlyItsOwnActions()
    {
        FzfBinding binding = SingleBinding("ctrl-a:+abort");

        CollectionAssert.AreEqual(new[] { Plain("abort") }, binding.Actions.ToArray());
    }

    [TestMethod]
    public void From_EmptyActionList_KeepsTheEarlierActions()
    {
        FzfOptions options = ParseOptions("--bind", "ctrl-a:up", "--bind", "ctrl-a:");

        FzfBinding binding = FzfBindings.From(options, false).Bindings.Single();

        CollectionAssert.AreEqual(new[] { Plain("up") }, binding.Actions.ToArray());
    }

    [TestMethod]
    public void From_PutOnAPrintableKey_GivesPut()
    {
        CollectionAssert.AreEqual(new[] { Plain("put") }, SingleBinding("a:put").Actions.ToArray());
    }

    [TestMethod]
    public void From_ActionNamesInUpperCase_AreGivenInLowerCase()
    {
        CollectionAssert.AreEqual(new[] { Plain("toggle-up"), new FzfBoundAction("unbind", "ctrl-a", FzfActionArgumentForm.Delimited) }, SingleBinding("tab:Toggle-Up+UNBIND(ctrl-a)").Actions.ToArray());
    }

    [TestMethod]
    [DataRow("return", "enter")]
    [DataRow("ctrl-m", "enter")]
    [DataRow("CTRL-M", "enter")]
    [DataRow("ctrl-i", "tab")]
    [DataRow("bs", "backspace")]
    [DataRow("bspace", "backspace")]
    [DataRow("btab", "shift-tab")]
    [DataRow("shift-tab", "shift-tab")]
    [DataRow("del", "delete")]
    [DataRow("pgup", "page-up")]
    [DataRow("pgdn", "page-down")]
    [DataRow("ctrl-6", "ctrl-^")]
    [DataRow("ctrl-_", "ctrl-/")]
    [DataRow("alt-enter", "ctrl-alt-m")]
    [DataRow("alt-return", "ctrl-alt-m")]
    [DataRow("ctrl-alt-m", "ctrl-alt-m")]
    [DataRow("alt-bs", "alt-backspace")]
    [DataRow("ctrl-bspace", "ctrl-backspace")]
    [DataRow("ctrl-alt-bs", "ctrl-alt-backspace")]
    [DataRow("shift-alt-up", "alt-shift-up")]
    [DataRow("alt-ctrl-page-down", "ctrl-alt-page-down")]
    [DataRow("shift-ctrl-home", "ctrl-shift-home")]
    [DataRow("Ctrl-Alt-Shift-Up", "ctrl-alt-shift-up")]
    [DataRow("space", "space")]
    [DataRow(" ", "space")]
    [DataRow("alt-space", "alt-space")]
    [DataRow("alt- ", "alt-space")]
    [DataRow("alt-J", "alt-J")]
    [DataRow("ALT-j", "alt-j")]
    [DataRow("CTRL-A", "ctrl-a")]
    [DataRow("ctrl-alt-X", "ctrl-alt-x")]
    [DataRow("F1", "f1")]
    [DataRow("F12", "f12")]
    [DataRow("A", "A")]
    [DataRow("\u00e9", "\u00e9")]
    [DataRow("left-click", "left-click")]
    public void From_KeyName_GivesTheEventsOneSpelling(string key, string spelling)
    {
        Assert.AreEqual(FzfBindingTrigger.Key(spelling), KeyTrigger(key));
    }

    [TestMethod]
    [DataRow("ctrl-h", false, "ctrl-backspace")]
    [DataRow("ctrl-h", true, "ctrl-h")]
    [DataRow("ctrl-alt-h", false, "ctrl-alt-backspace")]
    [DataRow("ctrl-alt-h", true, "ctrl-alt-h")]
    public void From_ControlH_IsControlBackspaceExceptOnWindows(string key, bool isWindows, string spelling)
    {
        Assert.AreEqual(FzfBindingTrigger.Key(spelling), KeyTrigger(key, isWindows));
    }

    [TestMethod]
    [DataRow("start")]
    [DataRow("load")]
    [DataRow("focus")]
    [DataRow("result")]
    [DataRow("result-final")]
    [DataRow("resize")]
    [DataRow("one")]
    [DataRow("zero")]
    [DataRow("backward-eof")]
    [DataRow("jump")]
    [DataRow("jump-cancel")]
    [DataRow("click-header")]
    [DataRow("click-footer")]
    [DataRow("multi")]
    public void From_EventName_GivesAnEventTrigger(string name)
    {
        Assert.AreEqual(FzfBindingTrigger.Event(name), SingleBinding(name.ToUpperInvariant() + ":abort").Trigger);
    }

    [TestMethod]
    [DataRow("::abort", ":")]
    [DataRow(",:abort", ",")]
    [DataRow("+:abort", "+")]
    [DataRow("alt-,:abort", "alt-,")]
    [DataRow("alt-::abort", "alt-:")]
    public void From_SeparatorKey_GivesTheCharacter(string expression, string spelling)
    {
        Assert.AreEqual(FzfBindingTrigger.Key(spelling), SingleBinding(expression).Trigger);
    }

    [TestMethod]
    public void From_ExpectTwoChords_GivesThemInOrder()
    {
        FzfBindings bindings = FzfBindings.From(ParseOptions("--expect=ctrl-a,alt-b"));

        CollectionAssert.AreEqual(new[] { FzfBindingTrigger.Key("ctrl-a"), FzfBindingTrigger.Key("alt-b") }, bindings.Expect.ToArray());
        Assert.IsEmpty(bindings.Bindings);
    }

    [TestMethod]
    public void From_ExpectAcrossOccurrences_GivesEachEventOnceInFirstOrder()
    {
        FzfOptions options = ParseOptions("--expect", "enter,ctrl-b", "--expect", "return,alt-,,ctrl-b,,");

        IReadOnlyList<FzfBindingTrigger> expect = FzfBindings.From(options, false).Expect;

        CollectionAssert.AreEqual(
            new[] { FzfBindingTrigger.Key("enter"), FzfBindingTrigger.Key("ctrl-b"), FzfBindingTrigger.Key("alt-,"), FzfBindingTrigger.Key(",") },
            expect.ToArray());
    }

    [TestMethod]
    public void From_ExpectThenNoExpect_HasNoExpectedKeys()
    {
        Assert.IsEmpty(FzfBindings.From(ParseOptions("--expect", "ctrl-a", "--no-expect")).Expect);
    }

    [TestMethod]
    [DataRow("ctrl-a:nope", "unknown action: nope")]
    [DataRow("ctrl-a:up+", "unknown action: ")]
    [DataRow("ctrl-a:put", "unable to put non-printable character")]
    [DataRow("ctrl-a", "bind action not specified: ctrl-a")]
    public void From_InvalidBinding_IsRejectedWhenParsed(string expression, string message)
    {
        Assert.AreEqual(message, ErrorOf("--bind", expression));
    }

    private sealed class BindingComparer : System.Collections.IComparer
    {
        public int Compare(object? x, object? y) =>
            x is FzfBinding left && y is FzfBinding right && left.Trigger == right.Trigger && left.Actions.SequenceEqual(right.Actions) ? 0 : 1;
    }
}
