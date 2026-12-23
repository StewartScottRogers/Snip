namespace Snip.Bat.Options;

/// <summary>An argument given on bat's command line, with its values and how often it was given.</summary>
/// <param name="spec">The argument.</param>
internal sealed class BatArgumentOccurrence(BatArgumentSpec spec)
{
    /// <summary>Gets the argument.</summary>
    public BatArgumentSpec Spec { get; } = spec;

    /// <summary>Gets the values, in order.</summary>
    public List<string> Values { get; } = [];

    /// <summary>Gets or sets how many times the argument was given.</summary>
    public int Count { get; set; }

    /// <summary>Gets or sets where the argument was last given, counted over every argument given.</summary>
    public int LastPosition { get; set; }

    /// <summary>Gets or sets a value indicating whether the argument was last given by its short name.</summary>
    public bool LastGivenShort { get; set; }
}
