# ADR-0559: snip disk reads the mouse as tcell does and acts on it as gdu does

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-546)

## Context

`--mouse` turns the mouse on in gdu 6.0.0's terminal UI. What it does comes from three places, read at gdu's versions (all
licences recorded in `Snip.Gdu.Tui.UnitLibrary/CLAUDE.md`): gdu's `onMouse`, tview v0.42.0's table, text view and click
detection, and tcell v2.13.10's mouse reports. The pinned binary was driven with mouse reports in a Windows pseudo-terminal.

- tcell turns every mouse report off and then asks for buttons, drags and moves in SGR form (`?1000`, `?1002`, `?1003`, `?1006`).
- gdu acts on the mouse over the listing alone: not over a dialog, the help, the scan's progress or the file viewer.
- A click selects a row; below the rows it selects the first. A double click opens the selected item wherever it is, a
  file in the viewer. The wheel moves the selection by one. Right and middle clicks do nothing, but count as the click before.
- tview gives the keys to what was clicked. After a click on the header, path or footer, the table's own keys (the moves and
  Enter) reach nothing while every other key works. While a filter is typed, a click on the table leaves only the table's keys.

## Decision

- `snip disk --mouse` follows all of the above, quirks included, and the differential tests compare the screens.
- The mouse is turned on with tcell's sequences when the terminal is taken and off with every way it is given back:
  quitting, the shell and suspend, a signal and the end of the process (ADR-0524).
- Mouse bytes are untrusted. A report with fewer than three numbers is dropped. A report in the older form, `ESC[M` and three
  bytes, is dropped with its bytes, where tcell types them as keys: column 68 of such a click is `d`. A control sequence over
  64 bytes is skipped to its end.
- No click answers a question or deletes: a page over the listing has the mouse to itself, and takes nothing from it.
- A click on a filter's line always gives it the keys, also after Enter left it, where gdu then acts on `q` or `d` as
  keys of the listing and types the rest into the line.

## Consequences

The two differences above are in `KnownDifferences.txt`.
