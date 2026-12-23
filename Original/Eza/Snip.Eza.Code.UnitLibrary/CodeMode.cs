namespace Snip.Eza.Code;

/// <summary>What <c>--code</c> and <c>--loc</c> show: their MODE.</summary>
public enum CodeMode
{
    /// <summary><c>both</c>, the default: the counts and each one's share of the code.</summary>
    Both,

    /// <summary><c>lines</c>: the counts.</summary>
    Lines,

    /// <summary><c>percent</c>: the shares.</summary>
    Percent,
}
