namespace Snip.Bat.Syntax.Highlighting;

/// <summary>What a match does to the context stack.</summary>
internal enum LinkedOperationKind
{
    /// <summary>Leaves the stack as it is.</summary>
    None,

    /// <summary>Pushes contexts.</summary>
    Push,

    /// <summary>Replaces the top context with contexts.</summary>
    Set,

    /// <summary>Pops contexts.</summary>
    Pop,
}
