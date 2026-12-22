using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;
using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui;

/// <summary>Types keys to a <see cref="TuiSession"/> and reads the rows it draws, without trailing spaces.</summary>
internal sealed class SessionDriver
{
    public SessionDriver(GduTuiOptions? options = null) => Session = new TuiSession(options ?? new GduTuiOptions(), Clock);

    public ManualClock Clock { get; } = new();

    public TuiSession Session { get; }

    public static SessionDriver Showing(GduTuiOptions? options, params string[] paths)
    {
        SessionDriver driver = new(options);
        driver.Session.Finish(new TreeLoadResult(FixtureTree.Scan(paths), null));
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

    public string[] Rows(int columns = 90, int rows = 10) => Rows(Session.Draw(columns, rows));

    public string All(int columns = 90, int rows = 50) => string.Join('\n', Rows(columns, rows));
}
