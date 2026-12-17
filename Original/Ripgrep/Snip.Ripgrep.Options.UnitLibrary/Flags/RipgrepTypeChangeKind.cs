namespace Snip.Ripgrep.Options.Flags;

/// <summary>Which file type flag a <see cref="RipgrepTypeChange"/> came from.</summary>
public enum RipgrepTypeChangeKind
{
    /// <summary><c>-t/--type</c>: search only files of this type.</summary>
    Select,

    /// <summary><c>-T/--type-not</c>: leave out files of this type.</summary>
    Negate,

    /// <summary><c>--type-add</c>: add a type definition.</summary>
    Add,

    /// <summary><c>--type-clear</c>: clear a type's globs.</summary>
    Clear,
}
