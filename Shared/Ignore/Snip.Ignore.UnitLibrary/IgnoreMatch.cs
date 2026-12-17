namespace Snip.Ignore;

/// <summary>What the ignore files say about one path.</summary>
public enum IgnoreMatch
{
    /// <summary>No ignore-file line matches the path.</summary>
    None,

    /// <summary>The deciding line ignores the path.</summary>
    Ignored,

    /// <summary>The deciding line starts with <c>!</c>, so the path is kept even when it is hidden.</summary>
    Whitelisted,
}
