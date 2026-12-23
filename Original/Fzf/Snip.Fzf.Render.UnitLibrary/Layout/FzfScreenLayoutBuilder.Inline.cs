using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Render.Borders;

namespace Snip.Fzf.Render.Layout;

/// <summary>Inline header and footer sections: <c>resizeWindows</c>'s <c>addInline</c> and <c>placeInlineStack</c>.</summary>
internal sealed partial class FzfScreenLayoutBuilder
{
    private static int InlineLines(List<FzfInlineSlot> slots) => slots.Where(slot => slot.ContentLines > 0).Sum(slot => slot.ContentLines + 1);

    /// <summary>fzf's <c>addInline</c>: queues an inline section, capped to the room inside the list's border.</summary>
    private void AddInline(int contentLines, FzfInlineRole role)
    {
        int remaining = availableLines - FzfLayoutRules.Lines(shapes.List) - InlineLines(inlineTop) - InlineLines(inlineBottom) - 1;
        FzfInlineSlot slot = new(role, remaining < 2 ? 0 : Constrain(contentLines, 1, remaining - 1));
        (bool onTop, bool isInner) = InlinePlace(role);
        List<FzfInlineSlot> stack = onTop ? inlineTop : inlineBottom;
        stack.Insert(isInner ? stack.Count : 0, slot);
    }

    /// <summary>fzf's <c>inlineMetaFor</c>: whether a section stacks at the top, and whether it sits next to the list.</summary>
    private (bool OnTop, bool IsInner) InlinePlace(FzfInlineRole role)
    {
        FzfLayout layout = settings.Layout;
        return role switch
        {
            FzfInlineRole.Header => (layout == FzfLayout.Reverse, false),
            FzfInlineRole.HeaderLines => (layout != FzfLayout.Default, true),
            _ => (layout != FzfLayout.Reverse, layout != FzfLayout.ReverseList),
        };
    }

    private static FzfSection? InlineOf(List<FzfInlineSection> placed, FzfInlineRole role) => placed.Find(inline => inline.Role == role)?.Section;

    /// <summary>Places the inline sections inside the list's border; none without a list border.</summary>
    private List<FzfInlineSection> PlaceInlineStacks()
    {
        List<FzfInlineSection> placed = [];
        if (listBorder is not null)
        {
            FzfRectangle window = list!.Value;
            PlaceInlineStack(placed, inlineTop, window.Top - inlineTopLines, 1);
            PlaceInlineStack(placed, inlineBottom, Bottom(window) + inlineBottomLines - 1, -1);
        }

        return placed;
    }

    /// <summary>
    /// fzf's <c>placeInlineStack</c>: each section's lines, outermost first, from <paramref name="startRow"/> toward the
    /// list (<paramref name="direction"/> 1 downward from the top, -1 upward from the bottom), with the separator line on
    /// its list side. A section with no room is an empty window that moves nothing.
    /// </summary>
    private void PlaceInlineStack(List<FzfInlineSection> placed, List<FzfInlineSlot> slots, int startRow, int direction)
    {
        int cursor = startRow;
        foreach (FzfInlineSlot slot in slots)
        {
            placed.Add(new FzfInlineSection(slot.Role, InlineSection(slot.ContentLines, cursor, direction), direction > 0, slot == slots[0]));
            cursor += direction * InlineLines([slot]);
        }
    }

    /// <summary>One inline section at <paramref name="cursor"/>: its lines and, on the list's side, its separator line across the list's border.</summary>
    private FzfSection InlineSection(int lines, int cursor, int direction)
    {
        FzfRectangle window = list!.Value;
        FzfRectangle border = listBorder!.Value;
        bool onTop = direction > 0;
        int windowTop = onTop ? cursor : cursor - lines + 1;
        FzfRectangle content = Window(windowTop, window.Left, window.Width, lines);
        if (lines == 0)
        {
            return new FzfSection(content, content, FzfBorderStyle.Inline);
        }

        int sectionTop = onTop ? windowTop : windowTop - 1;
        return new FzfSection(Window(sectionTop, border.Left, border.Width, lines + 1), content, FzfBorderStyle.Inline);
    }
}
