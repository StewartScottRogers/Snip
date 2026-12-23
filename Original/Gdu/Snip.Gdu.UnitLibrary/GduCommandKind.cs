namespace Snip.Gdu;

/// <summary>Which of gdu's cobra commands a command line runs.</summary>
internal enum GduCommandKind
{
    /// <summary><c>gdu</c> itself: scan, import or print the version or help.</summary>
    Root,

    /// <summary><c>gdu help [command]</c>.</summary>
    Help,

    /// <summary><c>gdu completion</c> without a shell, which prints its help.</summary>
    Completion,

    /// <summary><c>gdu completion &lt;shell&gt;</c>, which prints the shell's completion script.</summary>
    CompletionShell,

    /// <summary>The hidden <c>gdu __complete</c> the completion scripts call.</summary>
    DynamicCompletion,

    /// <summary>The hidden <c>gdu __completeNoDesc</c>, which leaves the descriptions out.</summary>
    DynamicCompletionWithoutDescriptions,
}
