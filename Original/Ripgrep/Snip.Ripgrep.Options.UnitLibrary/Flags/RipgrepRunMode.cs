namespace Snip.Ripgrep.Options.Flags;

/// <summary>What ripgrep does instead of, or as, a search.</summary>
public enum RipgrepRunMode
{
    /// <summary>Search the paths for the patterns (the default).</summary>
    Search,

    /// <summary><c>--files</c>: list the files that would be searched.</summary>
    Files,

    /// <summary><c>--type-list</c>: list the file types and their globs.</summary>
    TypeList,

    /// <summary><c>--generate</c>: print a man page or a shell completion script.</summary>
    Generate,
}
