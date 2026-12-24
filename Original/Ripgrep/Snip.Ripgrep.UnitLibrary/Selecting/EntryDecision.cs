namespace Snip.Ripgrep.Selecting;

/// <summary>The rule that decided about an entry.</summary>
/// <param name="IsSkipped">Whether it skips the entry; otherwise it keeps it, even when a weaker rule would skip it.</param>
/// <param name="Rule">The rule, as <see cref="MatchText"/> writes it.</param>
internal sealed record EntryDecision(bool IsSkipped, string Rule)
{
    /// <summary>The decision as rg writes it after the path.</summary>
    public override string ToString() => $"{(IsSkipped ? "Ignore" : "Whitelist")}(IgnoreMatch({Rule}))";
}
