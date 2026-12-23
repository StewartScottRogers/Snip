using Snip.Csvkit.Arguments.Input.Decompression;

namespace Snip.Csvkit.Arguments.UnitTests.Input.Decompression;

/// <summary>Short ways for a test's decoder to write its text.</summary>
internal static class DecompressedOutputWriting
{
    internal static void Write(this DecompressedOutput output, byte value) => output.Write([value]);

    internal static void WriteRepeated(this DecompressedOutput output, byte value, int count) => output.Write(Enumerable.Repeat(value, count).ToArray());
}
