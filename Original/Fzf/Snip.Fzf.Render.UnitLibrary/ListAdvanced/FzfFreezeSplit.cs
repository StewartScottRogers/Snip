using System.Text;
using Snip.Fzf.Render.List;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>
/// Where a text is cut into its frozen left fields, the middle that scrolls and its frozen right fields, as fzf 0.76.0's
/// <c>printHighlighted</c> cuts it for <c>--freeze-left</c> and <c>--freeze-right</c> (<c>src/terminal.go</c>, MIT).
/// </summary>
/// <param name="LeftEnd">The rune index after the frozen left fields, or -1 when none are frozen.</param>
/// <param name="RightStart">The rune index of the frozen right fields, or -1 when none are frozen.</param>
internal readonly record struct FzfFreezeSplit(int LeftEnd, int RightStart)
{
    /// <summary>Nothing frozen.</summary>
    public static FzfFreezeSplit None { get; } = new(-1, -1);

    /// <summary>The split of a whole text; nothing is frozen when lines wrap or do not scroll.</summary>
    /// <param name="runes">The text.</param>
    /// <param name="fields">Its fields.</param>
    /// <param name="settings">The list options.</param>
    /// <returns>The split.</returns>
    public static FzfFreezeSplit Of(Rune[] runes, IReadOnlyList<FzfItemField> fields, FzfAdvancedListSettings settings)
    {
        if (!settings.List.HorizontalScroll || settings.Wrap)
        {
            return None;
        }

        int leftEnd = settings.FreezeLeft > 0 && fields.Count > 0 ? TextEnd(runes, fields[Math.Min(settings.FreezeLeft, fields.Count) - 1]) : -1;
        int rightStart = settings.FreezeRight > 0 ? RightStartOf(fields, settings, leftEnd) : -1;
        return new FzfFreezeSplit(leftEnd, rightStart);
    }

    /// <summary>The split as it falls in <paramref name="line"/> of the text, counted from the line's start, where the left part ends at 0 when there is none.</summary>
    public FzfFreezeSplit Within(FzfRuneRange line) => new(
        LeftEnd > line.Start && LeftEnd < line.End ? LeftEnd - line.Start : 0,
        RightStart >= line.Start && RightStart < line.End ? RightStart - line.Start : -1);

    /// <summary>The right fields start at the delimiter before them; every field is on the right when that many are frozen and none on the left.</summary>
    private static int RightStartOf(IReadOnlyList<FzfItemField> fields, FzfAdvancedListSettings settings, int leftEnd)
    {
        int before = Math.Max(settings.FreezeLeft - 1, fields.Count - settings.FreezeRight - 1);
        if (before < 0)
        {
            return 0;
        }

        int start = before >= settings.FreezeLeft ? fields[before].Range.End - fields[before].DelimiterLength : -1;
        return Math.Max(start, leftEnd);
    }

    private static int TextEnd(Rune[] runes, FzfItemField field)
    {
        int end = field.Range.End;
        while (end > field.Range.Start && Rune.IsWhiteSpace(runes[end - 1]))
        {
            end--;
        }

        return end;
    }
}
