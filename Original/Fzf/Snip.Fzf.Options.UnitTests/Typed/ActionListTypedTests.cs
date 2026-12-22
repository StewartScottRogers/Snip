using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Options.Typed;

/// <summary>
/// <see cref="FzfActionList.TryParse"/> reads a transform's output as fzf 0.76.0's <c>parseSingleActionList</c> does.
/// Measured on the pinned fzf 0.76.0 (Linux, WSL, tmux, 2026-12-21) with <c>transform(cat FILE)</c>.
/// </summary>
[TestClass]
public sealed class ActionListTypedTests
{
    [TestMethod]
    [DataRow("change-prompt(a+b)+down", "change-prompt=a+b|down=")]
    [DataRow("+change-prompt(p)", "change-prompt=p")]
    [DataRow("reload:ls + x,y", "reload=ls + x,y")]
    [DataRow("", "")]
    public void TryParse_ValidList_GivesItsActions(string text, string actions)
    {
        Assert.IsTrue(FzfActionList.TryParse(text, new Rune(0), out IReadOnlyList<FzfBoundAction>? parsed));

        Assert.AreEqual(actions, string.Join("|", parsed.Select(action => $"{action.Name}={action.Argument}")));
    }

    [TestMethod]
    [DataRow("nope")]
    [DataRow("down+nope")]
    [DataRow("put")]
    public void TryParse_InvalidList_IsRefused(string text)
    {
        Assert.IsFalse(FzfActionList.TryParse(text, new Rune(0), out IReadOnlyList<FzfBoundAction>? parsed));

        Assert.IsNull(parsed);
    }

    [TestMethod]
    [DataRow('x')]
    [DataRow(' ')]
    public void TryParse_BarePut_IsAllowedForAPrintableKey(char pressed) =>
        Assert.IsTrue(FzfActionList.TryParse("put", new Rune(pressed), out _));

    [TestMethod]
    public void TryParse_Null_IsRefused() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfActionList.TryParse(null!, new Rune(0), out _));
}
