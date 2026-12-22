using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui;

/// <summary>Types keys to a <see cref="TuiSession"/> and reads the rows it draws, without trailing spaces.</summary>
internal sealed class SessionDriver
{
    public SessionDriver(GduTuiOptions? options = null) => Session = new TuiSession(options ?? new GduTuiOptions(), Fake.Machine, TryLendTerminal);

    public FakeMachine Fake { get; } = new();

    public ManualClock Clock => Fake.Clock;

    /// <summary>Whether the terminal is given back at the moment.</summary>
    public bool IsTerminalLent { get; private set; }

    /// <summary>Whether the terminal is gone once it was given back.</summary>
    public bool LosesTerminal { get; set; }

    public TuiSession Session { get; }

    public static SessionDriver Showing(GduTuiOptions? options, params string[] paths)
    {
        SessionDriver driver = new(options);
        driver.Session.List(new TreeLoadResult(FixtureTree.Scan(paths), null));
        return driver;
    }

    public static string[] Rows(ScreenBuffer screen) =>
        [.. Enumerable.Range(0, screen.Rows).Select(row => string.Concat(Enumerable.Range(0, screen.Columns).Select(column => screen[row, column].Text)).TrimEnd())];

    public SessionDriver Type(string characters)
    {
        foreach (char character in characters)
        {
            Session.Press(KeyPress.Typed(character));
        }

        return this;
    }

    public SessionDriver Press(params KeyKind[] keys)
    {
        foreach (KeyKind key in keys)
        {
            Session.Press(new KeyPress(key));
        }

        return this;
    }

    /// <summary>Does the work beside the UI and finishes it, as the loop does.</summary>
    public SessionDriver FinishWork()
    {
        Fake.DoWorkBeside();
        Session.FinishWork();
        return this;
    }

    public string[] Rows(int columns = 90, int rows = 10) => Rows(Session.Draw(columns, rows));

    public string All(int columns = 90, int rows = 50) => string.Join('\n', Rows(columns, rows));

    private bool TryLendTerminal(Action work)
    {
        IsTerminalLent = true;
        work();
        IsTerminalLent = false;
        return !LosesTerminal;
    }
}
