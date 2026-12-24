namespace Snip.Console.AiHelpPromises;

/// <summary>One command line, or one option, that <c>snip --ai-help</c> names in a code span.</summary>
/// <param name="Text">The code span as the help writes it.</param>
/// <param name="Attempts">The command lines after <c>snip</c> to try, each group for another part or owner of the promise.</param>
/// <param name="IsRefusal">Whether the help says that it is refused, rather than that it works.</param>
/// <param name="IsUnixOnly">Whether the help says that it is for Linux and macOS only.</param>
internal sealed record AiHelpPromise(string Text, IReadOnlyList<IReadOnlyList<string[]>> Attempts, bool IsRefusal, bool IsUnixOnly);
