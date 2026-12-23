namespace Snip.Bat.Options;

/// <summary>The options of the <c>bat cache</c> subcommand.</summary>
public sealed class BatCacheOptions
{
    /// <summary>Gets a value indicating whether -b/--build was given: build the syntax and theme cache.</summary>
    public bool Build { get; internal set; }

    /// <summary>Gets a value indicating whether -c/--clear was given: remove the cache.</summary>
    public bool Clear { get; internal set; }

    /// <summary>Gets the directory --source names to load syntaxes and themes from, or null.</summary>
    public string? Source { get; internal set; }

    /// <summary>Gets the directory --target names to store the cache in, or null.</summary>
    public string? Target { get; internal set; }

    /// <summary>Gets a value indicating whether --blank was given: build new sets instead of extending the defaults.</summary>
    public bool Blank { get; internal set; }

    /// <summary>Gets a value indicating whether --acknowledgements was given: build acknowledgements.bin.</summary>
    public bool Acknowledgements { get; internal set; }

    /// <summary>Gets a value indicating whether -h/--help was given; nothing after it was read.</summary>
    public bool Help { get; internal set; }

    /// <summary>Gets a value indicating whether the help was asked for as -h, which prints its short form.</summary>
    public bool ShortHelp { get; internal set; }
}
