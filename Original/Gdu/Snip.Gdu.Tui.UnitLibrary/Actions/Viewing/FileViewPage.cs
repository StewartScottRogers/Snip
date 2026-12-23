using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>
/// gdu's file viewer: the file's path and its text in the place of the listing, read a part at a time as it is scrolled.
/// q and Escape leave it. Reading runs beside the UI, so that a file that is slow to open or decompress can be
/// left at once; keys typed meanwhile wait for it.
/// </summary>
/// <param name="session">The UI.</param>
/// <param name="files">The disk.</param>
/// <param name="path">The file.</param>
/// <param name="mostHeld">The memory its lines may take, as <see cref="ViewedLines"/> has it.</param>
internal sealed class FileViewPage(TuiSession session, IViewedFiles files, string path, long mostHeld = ViewedLines.MostHeld) : IPage
{
    private const int FirstTextRow = 2;
    private const int RowsAroundText = 3;

    private readonly Queue<KeyPress> waitingKeys = [];
    private ViewedFile file = new(files, path);
    private ViewedLines text = new(mostHeld);
    private bool isShown;
    private bool isReading;
    private bool hasEnded;
    private bool hasLeft;
    private string? failureOnLeaving;
    private ButtonDialog? failureDialog;

    /// <summary>Opens the file and shows it, or says why not.</summary>
    public void Open()
    {
        session.OpenPage(this);
        Read(Movement.None);
    }

    /// <inheritdoc/>
    public void Draw(ScreenBuffer screen)
    {
        int height = Math.Max(0, screen.Rows - RowsAroundText);
        text.Resize(screen.Columns, height);
        if (!isShown)
        {
            return;
        }

        screen.Fill(new ScreenArea(1, 0, 1, screen.Columns), ScreenCell.Space(default));
        screen.Put(1, 0, new StyledText().Append($" --- {path} ---", session.Theme.Strong).Wrap(screen.Columns)[0], screen.Columns);
        screen.Fill(new ScreenArea(FirstTextRow, 0, height, screen.Columns), ScreenCell.Space(session.Theme.BoxText));
        int row = FirstTextRow;
        foreach (StyledText line in text.Draw(session.Theme.BoxText))
        {
            screen.Put(row++, 0, line, screen.Columns);
        }

        failureDialog?.Draw(screen);
    }

    /// <inheritdoc/>
    public bool Press(KeyPress key)
    {
        if (key.Kind == KeyKind.Interrupt)
        {
            Leave();
        }
        else if (failureDialog is not null)
        {
            failureDialog.Press(key);
        }
        else if (key.Kind == KeyKind.Escape || key.Character == 'q')
        {
            Leave();
            ShowFailureOnLeaving();
        }
        else if (isReading)
        {
            waitingKeys.Enqueue(key);
        }
        else
        {
            Scroll(key);
        }

        return true;
    }

    private void Scroll(KeyPress key)
    {
        Movement movement = MovementKeys.Of(key);
        if (text.HasLetGo && movement == Movement.First)
        {
            Restart();
        }
        else if (!hasEnded && ReadsOn(key) && text.IsNearEnd())
        {
            Read(movement);
        }
        else
        {
            TellWhenCutOff(movement);
            text.Move(movement);
        }
    }

    private void TellWhenCutOff(Movement movement)
    {
        if (text.IsCutOffAbove && movement is Movement.Up or Movement.PageUp)
        {
            session.ShowMessage(" The lines above are no longer held: press g to read the file again");
        }
    }

    // As in gdu, End goes to the end of what has been read and G reads on first.
    private static bool ReadsOn(KeyPress key) => key.Kind is KeyKind.Down or KeyKind.PageDown || key.Character is 'j' or 'G';

    private void Restart()
    {
        Close(file);
        file = new ViewedFile(files, path);
        text = new ViewedLines(mostHeld);
        hasEnded = false;
        Read(Movement.None);
    }

    private void Read(Movement movement)
    {
        isReading = true;
        session.RunBeside(file.ReadPart, part =>
        {
            isReading = false;
            if (!hasLeft)
            {
                Take(part, movement);
            }
        });
    }

    private void Take(ViewedPart part, Movement movement)
    {
        if (part.IsNotRegular || part.OpeningFailure is not null)
        {
            Refuse(part);
            return;
        }

        text.Add(part.Lines);
        text.Move(movement);
        hasEnded = part.IsLast;
        if (part.ReadFailure is not null)
        {
            TakeFailure(part.ReadFailure);
        }

        isShown = true;
        PressWaitingKeys();
    }

    // How far a page scrolls is known once a frame has been drawn, so keys typed before that wait for it.
    private void PressWaitingKeys()
    {
        if (waitingKeys.Count > 0 && !text.IsSized)
        {
            isReading = true;
            session.RunBeside(() => true, _ =>
            {
                isReading = false;
                if (!hasLeft)
                {
                    PressWaitingKeys();
                }
            });
        }

        while (!isReading && waitingKeys.TryDequeue(out KeyPress key))
        {
            Press(key);
        }
    }

    // gdu's error over the first part is hidden behind the text until the file is left.
    private void TakeFailure(string failure)
    {
        if (isShown)
        {
            failureDialog = new ButtonDialog(session.Theme, session.Theme.ErrorBackground, failure, ["ok"], _ => failureDialog = null);
        }
        else
        {
            failureOnLeaving = failure;
        }
    }

    private void ShowFailureOnLeaving()
    {
        if (failureOnLeaving is not null)
        {
            session.ShowError(failureOnLeaving);
        }
    }

    // The keys typed since then are for what is there instead.
    private void Refuse(ViewedPart part)
    {
        Leave();
        if (part.OpeningFailure is null)
        {
            session.ShowMessage(" Only regular files can be viewed");
        }
        else
        {
            session.ShowError(part.OpeningFailure);
        }

        while (session.Outcome is null && waitingKeys.TryDequeue(out KeyPress key))
        {
            session.Press(key);
        }
    }

    private void Leave()
    {
        hasLeft = true;
        session.ClosePage(this);
        Close(file);
    }

    // Beside the UI, since it waits for a read that is running.
    private void Close(ViewedFile left) => session.RunBeside(
        () =>
        {
            left.Dispose();
            return true;
        },
        _ => { });
}
