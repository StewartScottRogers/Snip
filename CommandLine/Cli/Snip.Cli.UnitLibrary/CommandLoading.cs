using Snip.Command.Abstractions;

namespace Snip.Cli;

/// <summary>
/// Lets <c>snip --help</c> and <c>snip --ai-help</c> list every command when one command's library cannot be loaded, because a
/// file of it is missing, damaged or blocked by the computer (ADR-0578).
/// </summary>
internal static class CommandLoading
{
    /// <summary>What a listing says of a command whose library cannot be loaded.</summary>
    public const string CannotBeLoaded = "cannot be loaded: a file it needs is missing, damaged or blocked";

    /// <summary>Gets a text that is read from a command, or another one when the command's library cannot be loaded.</summary>
    /// <param name="describe">Reads the text from the command.</param>
    /// <param name="otherwise">The text when the library cannot be loaded.</param>
    /// <returns>The text to write.</returns>
    public static string DescribeOr(Func<string> describe, string otherwise = CannotBeLoaded)
    {
        try
        {
            return describe();
        }
        catch (Exception failure) when (failure is IOException or BadImageFormatException or TypeLoadException)
        {
            return otherwise;
        }
    }
}
