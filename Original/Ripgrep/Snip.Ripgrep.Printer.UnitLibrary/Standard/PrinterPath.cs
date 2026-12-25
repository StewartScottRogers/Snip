using System.Text;

namespace Snip.Ripgrep.Printer.Standard;

/// <summary>Turns a path into the bytes ripgrep prints, applying <c>--path-separator</c> and, for a terminal, replacing control characters.</summary>
internal static class PrinterPath
{
    /// <summary>Returns the bytes printed for a path.</summary>
    /// <param name="path">The path as ripgrep shows it.</param>
    /// <param name="options">The printer options holding the path separator and whether the output is a terminal.</param>
    /// <returns>The path's UTF-8 bytes with each separator replaced when <c>--path-separator</c> is given, then made harmless for a terminal.</returns>
    public static byte[] Render(string path, StandardPrinterOptions options)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(path);
        if (options.PathSeparator is byte separator)
        {
            for (int index = 0; index < bytes.Length; index++)
            {
                if (IsSeparator(bytes[index], options.BackslashIsPathSeparator))
                {
                    bytes[index] = separator;
                }
            }
        }

        return options.ToTerminal ? TerminalPath.ReplaceControls(bytes) : bytes;
    }

    private static bool IsSeparator(byte value, bool backslashIsSeparator) =>
        value == (byte)'/' || (backslashIsSeparator && value == (byte)'\\');
}
