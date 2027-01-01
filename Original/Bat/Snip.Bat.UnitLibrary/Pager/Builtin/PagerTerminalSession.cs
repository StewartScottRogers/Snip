using System.Text;
using Snip.TerminalDevices;

namespace Snip.Bat.Pager.Builtin;

/// <summary>The terminal while the pager has it: raw mode, the alternate screen, mouse reports and no cursor, all undone by
/// <see cref="Restore"/>.</summary>
/// <param name="device">The terminal.</param>
internal sealed class PagerTerminalSession(ITerminalDevice device)
{
    private const string Enter = "\x1b[?1049h\x1b[?1000h\x1b[?1006h\x1b[?25l";
    private const string Leave = "\x1b[0m\x1b[?25h\x1b[?1006l\x1b[?1000l\x1b[?1049l";

    private readonly Lock gate = new();
    private bool isEntered;

    /// <summary>Takes the terminal over.</summary>
    /// <exception cref="IOException">The terminal refused.</exception>
    public void Take()
    {
        lock (gate)
        {
            isEntered = true;
            device.EnterRawMode();
            Write(Enter);
        }
    }

    /// <summary>Writes to the terminal.</summary>
    /// <param name="text">The text and escape sequences.</param>
    public void Write(string text) => device.Write(Encoding.UTF8.GetBytes(text));

    /// <summary>Gives the terminal back as it was. A second call does nothing, and a terminal that is gone is left.</summary>
    public void Restore()
    {
        lock (gate)
        {
            if (!isEntered)
            {
                return;
            }

            isEntered = false;
            try
            {
                Write(Leave); // Before the mode: a Windows console may stop reading escape sequences with it.
            }
            catch (IOException)
            {
                // Nothing more can be written.
            }

            device.RestoreMode();
        }
    }
}
