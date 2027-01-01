using System.Text;

namespace Snip.Bat.Pager.Builtin;

/// <summary>The bottom row, translated from minus's <c>format_prompt</c>: the prompt or a message, then the number typed, the match
/// gone to and follow mode at the right.</summary>
internal static class PagerPromptLine
{
    private const string PromptColours = "\x1b[2;40;37m";
    private const string MessageColours = "\x1b[30;1;41m";
    private const string NumberColours = "\x1b[30;43m";
    private const string MatchColours = "\x1b[30;44m";
    private const string Bold = "\x1b[1m";
    private const string Reset = "\x1b[0m";

    /// <summary>Lays the row out.</summary>
    /// <param name="columns">The terminal's columns.</param>
    /// <param name="text">The prompt, or the message.</param>
    /// <param name="isMessage">Whether it is a message.</param>
    /// <param name="number">The number typed before a key, or empty.</param>
    /// <param name="matches">The match gone to and their number, or empty.</param>
    /// <param name="follows">Whether follow mode is on.</param>
    /// <returns>The row with its colours.</returns>
    public static string Format(int columns, string text, bool isMessage, string number, string matches, bool follows)
    {
        string prefix = number.Length == 0 ? string.Empty : $" {number} ";
        string search = matches.Length == 0 ? string.Empty : $" {matches} ";
        string follow = follows ? "[F]" : string.Empty;
        int room = Math.Max(columns - prefix.Length - search.Length - follow.Length, 0);
        string shown = PagerText.Crop(text, 0, room);

        StringBuilder line = new(isMessage ? MessageColours : PromptColours);
        line.Append(shown).Append(' ', room - PagerText.Width(shown));
        Append(line, NumberColours, prefix);
        Append(line, MatchColours, search);
        Append(line, Bold, follow);
        return line.Append(Reset).ToString();
    }

    private static void Append(StringBuilder line, string colours, string text)
    {
        if (text.Length > 0)
        {
            line.Append(colours).Append(text);
        }
    }
}
