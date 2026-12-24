namespace Snip.Mcp;

/// <summary>A tool call's result as it goes to the client.</summary>
/// <param name="IsError">Whether the call failed, as <see cref="SnipToolResult.IsError"/> says.</param>
/// <param name="Json">The object <see cref="SnipToolResult.ToJson"/> writes, in UTF-8.</param>
public sealed record CallWorkerAnswer(bool IsError, byte[] Json)
{
    /// <summary>Writes a result.</summary>
    /// <param name="result">The result.</param>
    /// <returns>The answer.</returns>
    internal static CallWorkerAnswer Of(SnipToolResult result) => new(result.IsError, result.ToUtf8Json());
}
