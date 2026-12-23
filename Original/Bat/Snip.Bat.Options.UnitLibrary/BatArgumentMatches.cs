namespace Snip.Bat.Options;

/// <summary>The arguments and files a clap parse of bat's command line found, in the order they were first given.</summary>
internal sealed class BatArgumentMatches
{
    /// <summary>Gets the arguments, in the order they were first given.</summary>
    public List<BatArgumentOccurrence> Arguments { get; } = [];

    /// <summary>Gets the FILE arguments, in order.</summary>
    public List<string> Files { get; } = [];

    /// <summary>Gets or sets a value indicating whether an argument with <see cref="BatArgumentSpec.EndsParse"/> ended the parse.</summary>
    public bool ParseEnded { get; set; }

    /// <summary>Finds the occurrence of an argument, or null.</summary>
    /// <param name="spec">The argument.</param>
    /// <returns>The occurrence, or null.</returns>
    public BatArgumentOccurrence? Find(BatArgumentSpec spec) => Arguments.Find(occurrence => occurrence.Spec == spec);
}
