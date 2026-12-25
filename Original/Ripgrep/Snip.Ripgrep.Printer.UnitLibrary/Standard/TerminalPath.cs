using System.Buffers;
using System.Text;

namespace Snip.Ripgrep.Printer.Standard;

/// <summary>
/// Makes the bytes of a path harmless to a terminal as rg 16.0.0 does: U+FFFD in the place of each control character, a tab
/// included, and of each byte 80 to 9F that is not UTF-8, which some terminals take for one (ADR-0452). Everything else stays.
/// </summary>
internal static class TerminalPath
{
    private const byte FirstC1 = 0x80;
    private const byte LastC1 = 0x9F;

    /// <summary>Replaces the control characters.</summary>
    /// <param name="path">The path's bytes, after <c>--path-separator</c>.</param>
    /// <returns>The bytes to write to a terminal.</returns>
    public static byte[] ReplaceControls(ReadOnlySpan<byte> path)
    {
        using MemoryStream shown = new(path.Length);
        while (!path.IsEmpty)
        {
            bool isValid = Rune.DecodeFromUtf8(path, out Rune character, out int length) == OperationStatus.Done;
            shown.Write(IsControl(isValid, character, path[..length]) ? "\uFFFD"u8 : path[..length]);
            path = path[length..];
        }

        return shown.ToArray();
    }

    // The bytes of a character cut short stay, whatever they are.
    private static bool IsControl(bool isValid, Rune character, ReadOnlySpan<byte> bytes) =>
        isValid ? Rune.IsControl(character) : bytes is [>= FirstC1 and <= LastC1];
}
