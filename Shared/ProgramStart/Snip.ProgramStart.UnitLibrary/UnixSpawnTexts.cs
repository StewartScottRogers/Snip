using Snip.UnixPaths;

namespace Snip.ProgramStart;

/// <summary>The texts of a <see cref="UnixSpawnRequest"/> as the C library takes them: bytes, each with a NUL at the end.</summary>
/// <param name="Path">The program's file.</param>
/// <param name="Arguments">Its arguments.</param>
/// <param name="Environment">Its variables.</param>
/// <param name="WorkingDirectory">Its directory, or <see langword="null"/>.</param>
internal sealed record UnixSpawnTexts(byte[] Path, byte[][] Arguments, byte[][] Environment, byte[]? WorkingDirectory)
{
    /// <summary>Gives the texts, or none when one of them holds a NUL.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The bytes, or <see langword="null"/>: the C library would end the text at the NUL and start something else.</returns>
    public static UnixSpawnTexts? Of(UnixSpawnRequest request)
    {
        IEnumerable<string> texts = [request.Path, .. request.Arguments, .. request.Environment, request.WorkingDirectory ?? string.Empty];
        return texts.Any(text => text.Contains('\0', StringComparison.Ordinal))
            ? null
            : new UnixSpawnTexts(
                PathBytes.NullTerminated(request.Path),
                [.. request.Arguments.Select(PathBytes.NullTerminated)],
                [.. request.Environment.Select(PathBytes.NullTerminated)],
                request.WorkingDirectory is string directory ? PathBytes.NullTerminated(directory) : null);
    }
}
