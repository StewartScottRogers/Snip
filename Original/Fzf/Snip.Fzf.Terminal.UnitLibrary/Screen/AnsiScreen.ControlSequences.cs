using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Screen;

/// <content>Control sequences (<c>ESC [</c>): cursor moves, the DEC private modes, saved cursors and SGR.</content>
public sealed partial class AnsiScreen
{
    private const int AutoWrapMode = 7;
    private const int CursorVisibleMode = 25;
    private const int AlternateScreenMode = 1049;
    private const int SynchronizedOutputMode = 2026;

    private readonly Dictionary<char, Action<ControlSequence>> controlSequences;
    private readonly Dictionary<int, Action<bool>> privateModes;
    private CursorState? savedCursor;
    private CursorState? cursorBeforeAlternateScreen;

    /// <inheritdoc/>
    void IAnsiSequenceReceiver.ControlSequence(ControlSequence sequence)
    {
        lastPrinted = null;
        Action<ControlSequence>? perform = sequence.Intermediates.Length > 0 ? null : FindControlSequence(sequence.Prefix, sequence.Final);
        perform?.Invoke(sequence);
    }

    private Action<ControlSequence>? FindControlSequence(char prefix, char final) => prefix switch
    {
        '\0' => controlSequences.GetValueOrDefault(final),
        '?' => final switch
        {
            'h' => sequence => SetPrivateModes(sequence.Parameters, enabled: true),
            'l' => sequence => SetPrivateModes(sequence.Parameters, enabled: false),
            _ => null,
        },
        _ => null,
    };

    private Dictionary<char, Action<ControlSequence>> CreateControlSequenceTable() => new()
    {
        ['A'] = sequence => MoveCursorUp(sequence.ParameterOr(0, 1)),
        ['B'] = sequence => MoveCursorDown(sequence.ParameterOr(0, 1)),
        ['C'] = sequence => MoveCursorTo(row, column + sequence.ParameterOr(0, 1)),
        ['D'] = sequence => MoveCursorTo(row, column - sequence.ParameterOr(0, 1)),
        ['E'] = sequence => MoveCursorDown(sequence.ParameterOr(0, 1), toFirstColumn: true),
        ['F'] = sequence => MoveCursorUp(sequence.ParameterOr(0, 1), toFirstColumn: true),
        ['G'] = sequence => MoveCursorTo(row, sequence.ParameterOr(0, 1) - 1),
        ['d'] = sequence => MoveCursorTo(sequence.ParameterOr(0, 1) - 1, column),
        ['H'] = MoveCursorToPosition,
        ['f'] = MoveCursorToPosition,
        ['J'] = sequence => EraseInDisplay(sequence.ParameterOr(0, 0)),
        ['K'] = sequence => EraseInLine(sequence.ParameterOr(0, 0)),
        ['X'] = sequence => EraseCells(row, column, Math.Min(column + sequence.ParameterOr(0, 1), Size.Columns)),
        ['L'] = sequence => InsertLines(sequence.ParameterOr(0, 1)),
        ['M'] = sequence => DeleteLines(sequence.ParameterOr(0, 1)),
        ['S'] = sequence => ScrollUp(scrollTop, scrollBottom, sequence.ParameterOr(0, 1)),
        ['T'] = sequence => ScrollDown(scrollTop, scrollBottom, sequence.ParameterOr(0, 1)),
        ['r'] = SetScrollRegion,
        ['s'] = _ => SaveCursor(),
        ['u'] = _ => RestoreCursor(),
        ['m'] = sequence => style = SgrParser.Apply(style, sequence.Parameters),
    };

    private void MoveCursorToPosition(ControlSequence sequence) =>
        MoveCursorTo(sequence.ParameterOr(0, 1) - 1, sequence.ParameterOr(1, 1) - 1);

    private void MoveCursorUp(int count, bool toFirstColumn = false)
    {
        int limit = row >= scrollTop ? scrollTop : 0;
        MoveCursorTo(Math.Max(row - count, limit), toFirstColumn ? 0 : column);
    }

    private void MoveCursorDown(int count, bool toFirstColumn = false)
    {
        int limit = row <= scrollBottom ? scrollBottom : Size.Rows - 1;
        MoveCursorTo(Math.Min(row + count, limit), toFirstColumn ? 0 : column);
    }

    private void SetPrivateModes(IReadOnlyList<int> modes, bool enabled)
    {
        foreach (int mode in modes)
        {
            SetPrivateMode(mode, enabled);
        }
    }

    private void SetPrivateMode(int mode, bool enabled)
    {
        if (privateModes.TryGetValue(mode, out Action<bool>? set))
        {
            set(enabled);
        }
    }

    private Dictionary<int, Action<bool>> CreatePrivateModeTable() => new()
    {
        [AutoWrapMode] = SetAutoWrap,
        [CursorVisibleMode] = enabled => IsCursorVisible = enabled,
        [AlternateScreenMode] = SwitchAlternateScreen,
        [SynchronizedOutputMode] = enabled => IsSynchronizedOutputActive = enabled,
    };

    private void SetAutoWrap(bool enabled)
    {
        IsAutoWrapEnabled = enabled;
        wrapPending = false;
    }

    private void SwitchAlternateScreen(bool enter)
    {
        if (enter == IsAlternateScreenActive)
        {
            return;
        }

        if (enter)
        {
            cursorBeforeAlternateScreen = CurrentCursor();
            AlternateFrame = new ScreenFrame(Size);
            IsAlternateScreenActive = true;
        }
        else
        {
            IsAlternateScreenActive = false;
            Restore(cursorBeforeAlternateScreen);
        }
    }

    private void SaveCursor() => savedCursor = CurrentCursor();

    private void RestoreCursor() => Restore(savedCursor);

    private CursorState CurrentCursor() => new(row, column, style);

    private void Restore(CursorState? saved)
    {
        CursorState restored = saved ?? default;
        MoveCursorTo(restored.Row, restored.Column);
        style = restored.Style;
    }

    private readonly record struct CursorState(int Row, int Column, CellStyle Style);
}
