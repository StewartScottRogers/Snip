namespace Snip.Fzf.Finder.Loop;

/// <summary>What a finder that has not shown itself yet does.</summary>
internal enum FzfStartChoice
{
    /// <summary>It waits for more.</summary>
    Wait,

    /// <summary>It takes the terminal and shows itself.</summary>
    Start,

    /// <summary>It prints what matched and ends, without ever taking the terminal.</summary>
    PrintAndEnd,
}
