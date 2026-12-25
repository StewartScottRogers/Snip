using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>Takes characters out of what a part of a .NET expression matches, without a look-around, which .NET's linear engine refuses.</summary>
internal static class ClassSubtraction
{
    /// <summary>A class, with the one it leaves out when there is one, as <see cref="RustRegex.RustRegexTranslator"/> writes them: brackets in it are escaped.</summary>
    public static readonly Regex Written = new(
        @"^\[(?<sign>\^?)(?<body>(?:\\.|[^\\\[\]])*?)(?:-\[(?<left>(?:\\.|[^\\\[\]])*)\])?\]$", RegexOptions.CultureInvariant | RegexOptions.Singleline);

    /// <summary>The start of a class that leaves out another one already. Brackets that are members are escaped.</summary>
    private static readonly Regex LeavesOutAnother = new(@"^\[(?:\\.|[^\\\[])+\[", RegexOptions.CultureInvariant | RegexOptions.Singleline);

    /// <summary>Writes a part that matches more than one character so that it does not match some of them.</summary>
    /// <param name="text">A class, or an escape such as <c>\W</c>.</param>
    /// <param name="characters">The characters to leave out, as written in a class.</param>
    public static string LeaveOut(string text, string characters)
    {
        if (text[0] != '[')
        {
            return $"[{text}-[{characters}]]";
        }

        // A class can only leave out one other class.
        return LeavesOutAnother.IsMatch(text) ? $"{text[..^2]}{characters}]]" : $"{text[..^1]}-[{characters}]]";
    }
}
