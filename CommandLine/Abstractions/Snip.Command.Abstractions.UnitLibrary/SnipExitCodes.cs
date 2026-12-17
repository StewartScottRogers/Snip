namespace Snip.Command.Abstractions;

/// <summary>
/// Exit codes Snip itself returns. A ported command returns its upstream's own exit codes.
/// </summary>
public static class SnipExitCodes
{
    /// <summary>The command succeeded.</summary>
    public const int Success = 0;

    /// <summary>The command line was not understood, or the command is not yet ported.</summary>
    public const int UsageError = 2;
}
