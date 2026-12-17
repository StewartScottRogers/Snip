using System.Text;
using Snip.Bat.Paging.Ranges;

namespace Snip.Bat.Paging.Tests.Ranges;

/// <summary>
/// Composes the walker and the squeezer the way bat 0.27.0's plain printer does, so tests can compare whole
/// outputs with what the pinned binary printed.
/// </summary>
internal static class PlainPrinting
{
    /// <summary>Splits text into lines, each keeping its <c>\n</c>.</summary>
    public static string[] SplitLines(string content)
    {
        List<string> lines = [];
        int start = 0;
        for (int index = content.IndexOf('\n'); index >= 0; index = content.IndexOf('\n', start))
        {
            lines.Add(content[start..(index + 1)]);
            start = index + 1;
        }

        if (start < content.Length)
        {
            lines.Add(content[start..]);
        }

        return [.. lines];
    }

    /// <summary>What <c>bat --no-config [-r ranges...] [-s --squeeze-limit N]</c> prints when piped.</summary>
    public static string Print(string content, string[] lineRanges, BlankLineSqueezer? squeezer = null)
    {
        Assert.IsTrue(LineRanges.TryParse(lineRanges, out LineRanges ranges, out _));
        StringBuilder output = new();
        foreach (WalkedLine<string> walked in LineRangeWalker.Walk(SplitLines(content), ranges, snip: false))
        {
            bool squeezed = squeezer is not null && !squeezer.Admit(Encoding.UTF8.GetBytes(walked.Line));
            if (!squeezed && !walked.IsOutOfRange)
            {
                output.Append(walked.Line);
            }
        }

        return output.ToString();
    }
}
