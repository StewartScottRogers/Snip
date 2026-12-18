using System;
using System.Collections.Generic;
using System.Linq;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Options.Typed;

/// <summary>
/// <see cref="FzfKeyList.Parse(string)"/> reads the <c>KEYS</c> of <c>trigger</c>, <c>unbind</c>, <c>rebind</c> and
/// <c>toggle-bind</c> as fzf 0.76.0's <c>parseKeyChords</c> does, and <see cref="FzfBindings.ExpectedKeys"/> keeps the
/// spelling fzf prints for each <c>--expect</c> key. Measured on the pinned fzf 0.76.0 (Linux, WSL, <c>script</c>,
/// 2026-12-18): <c>--expect=RETURN</c> then Enter prints <c>RETURN</c>; <c>--expect=ctrl-m --expect=return</c> prints
/// <c>return</c>; <c>--expect=return,ctrl-m</c> prints <c>ctrl-m</c>; <c>--expect=ALT-,</c> then Alt-comma prints
/// <c>ALT-,</c>. <c>fzf --expect=</c> says <c>key names required</c> and <c>fzf --expect=nope</c> says
/// <c>unsupported key: nope</c>, both exit 2.
/// </summary>
[TestClass]
public sealed class KeyListTypedTests
{
    private static FzfOptions ParseOptions(params string[] arguments)
    {
        FzfOptionsParseResult result = FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path), _ => false);
        Assert.IsNull(result.ErrorMessage);
        return result.Options!;
    }

    private static FzfBindingTrigger Key(string name) => FzfBindingTrigger.Key(name);

    [TestMethod]
    public void Parse_KeysWithAnAltComma_GivesTheTriggersInOrder()
    {
        IReadOnlyList<FzfBindingTrigger> triggers = FzfKeyList.Parse("ctrl-a,alt-,,enter", isWindows: false);

        CollectionAssert.AreEqual(new[] { Key("ctrl-a"), Key("alt-,"), Key("enter") }, triggers.ToArray());
    }

    [TestMethod]
    public void Parse_OnThisPlatform_GivesTheTriggers()
    {
        CollectionAssert.AreEqual(new[] { Key("ctrl-a"), Key("enter") }, FzfKeyList.Parse("CTRL-A,return").ToArray());
    }

    [TestMethod]
    public void Parse_EventsAndTimer_GiveTheirTriggers()
    {
        IReadOnlyList<FzfBindingTrigger> triggers = FzfKeyList.Parse("start,Change,every(0.5)", isWindows: false);

        CollectionAssert.AreEqual(
            new[] { FzfBindingTrigger.Event("start"), FzfBindingTrigger.Event("change"), FzfBindingTrigger.Every(TimeSpan.FromMilliseconds(500)) },
            triggers.ToArray());
    }

    [TestMethod]
    [DataRow(false, "ctrl-backspace")]
    [DataRow(true, "ctrl-h")]
    public void Parse_ControlH_IsReadForThePlatform(bool isWindows, string spelling)
    {
        CollectionAssert.AreEqual(new[] { Key(spelling) }, FzfKeyList.Parse("ctrl-h", isWindows).ToArray());
    }

    [TestMethod]
    [DataRow("", "key names required")]
    [DataRow("ctrl-a,nope", "unsupported key: nope")]
    [DataRow("every(0)", "every() requires a positive number of seconds")]
    public void Parse_InvalidList_GivesFzfsMessage(string keys, string message)
    {
        FormatException error = Assert.ThrowsExactly<FormatException>(() => FzfKeyList.Parse(keys, isWindows: false));

        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void Parse_Null_IsRefused()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfKeyList.Parse(null!));
    }

    [TestMethod]
    public void ExpectedKeys_UpperCaseReturn_IsSpelledAsWritten()
    {
        FzfBindings bindings = FzfBindings.From(ParseOptions("--expect=RETURN"), false);

        CollectionAssert.AreEqual(new[] { new FzfExpectedKey(Key("enter"), "RETURN") }, bindings.ExpectedKeys.ToArray());
    }

    [TestMethod]
    public void ExpectedKeys_SameEventAcrossOccurrences_IsSpelledAsLastWritten()
    {
        FzfBindings bindings = FzfBindings.From(ParseOptions("--expect=ctrl-m", "--expect=return"), false);

        CollectionAssert.AreEqual(new[] { new FzfExpectedKey(Key("enter"), "return") }, bindings.ExpectedKeys.ToArray());
    }

    [TestMethod]
    public void ExpectedKeys_SameEventWithinOneValue_IsSpelledAsLastWritten()
    {
        FzfBindings bindings = FzfBindings.From(ParseOptions("--expect=return,ctrl-x,ctrl-m"), false);

        CollectionAssert.AreEqual(
            new[] { new FzfExpectedKey(Key("enter"), "ctrl-m"), new FzfExpectedKey(Key("ctrl-x"), "ctrl-x") },
            bindings.ExpectedKeys.ToArray());
        CollectionAssert.AreEqual(new[] { Key("enter"), Key("ctrl-x") }, bindings.Expect.ToArray());
    }

    [TestMethod]
    public void ExpectedKeys_AltComma_KeepsItsCase()
    {
        FzfBindings bindings = FzfBindings.From(ParseOptions("--expect=ALT-,"), false);

        CollectionAssert.AreEqual(new[] { new FzfExpectedKey(Key("alt-,"), "ALT-,") }, bindings.ExpectedKeys.ToArray());
    }

    [TestMethod]
    public void ExpectedKeys_NoExpect_IsEmpty()
    {
        Assert.IsEmpty(FzfBindings.From(ParseOptions("--expect=ctrl-a", "--no-expect")).ExpectedKeys);
        Assert.IsEmpty(new FzfBindings([], []).ExpectedKeys);
    }
}
