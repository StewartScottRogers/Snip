# Snip.Gdu.Tui.UnitLibrary

gdu 6.0.0's terminal UI behind `snip disk`: the directory listing, its keys, dialogs and the progress of a scan (ADR-0196).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- The pinned gdu 6.0.0 decides every text, colour and position: measure it in a pseudo-terminal before pinning one.
- `GduScreenDifferentialTests` (`Conformance/Gdu`) sends the same keys to both UIs on Windows and Linux and compares the screens (ADR-0310, ADR-0561). A
  key that only looks gets a case there, and its name in `GduScreens.HarmlessKeys`; one that changes something never does.
- `GduTui` is the entry: `Scan`, `Browse` and `ShowDisks` run until the user quits and give a `GduTuiOutcome`. What is printed after
  that is `Snip.Gdu`'s (`GduTuiRun`).
- The machine comes in through `TuiMachine`. Nothing else here touches the terminal, the environment or the clock.
- Off Windows the UI ends itself on a signal and on a terminal closed under it (ADR-0524): `TerminalScreen` notes them, and the
  loop in `GduTui` acts on them on the UI's thread. Never let a read or write of the terminal throw past `TerminalScreen`.
- All of the UI runs on one thread. Scans and other slow work run beside it through `TuiSession.RunBeside`, which gives the
  result back on the UI's thread.
- Child processes are started only through `TuiMachine.ChildProcesses` (`Processes/`), and one that needs the terminal
  only inside `TuiSession.GiveTerminalBackWhile`. `SystemChildProcesses` asks `SideEffectGate` before every start.
- Sizes and counts of an export are untrusted: add them up with `WrappingSum`, never `Sum`, which throws, and let a bar take any percentage (ADR-0365).
- `WorkingDirectory.MoveTo` is the only way to change the working directory: it takes names that are not UTF-8 (ADR-0297).
- Move only through `TuiSession.ChangeWorkingDirectory`: the session moves the process back when it ends, since it may run in an
  application that goes on (`Snip.Api`).
- A colour or sort name of the config file goes into a tag as gdu's does, through `TaggedText.AppendTagged` (ADR-0320); everything
  else goes through `Append`, so that a name that looks like a tag is shown.
- File names and what files hold go through `StyledText.Append`, which drops control characters: never write either to the
  terminal any other way.
- What lies in a browsed archive is not on the disk, whatever is at its path (ADR-0346). A key that changes, opens or starts something
  asks `Browser.ListsArchive` first, as gdu does, and whatever acts on an item asks `DiskItem.LiesInArchive`.
- A collapsed row (`--collapse-path`, `Listing/CollapsedPath`) has two items: `ListingRow.Item` is the last directory of the chain,
  which keys mark, open and delete; `Collapsed.First` is what is sorted, filtered and totalled. The `/..` row leads to
  `DirectoryBrowser.ParentRowItem`, not always the parent. Both read the tree alone, never the disk.
- `browse-parent-dirs` (`Loading/ParentDirectoryLoad`) makes the directory above the scanned root, so the old root can then be
  deleted; as in gdu the marks stay, standing for nothing listed.
- The mouse (ADR-0559) acts on the listing alone: a page shown over it never takes a click, so none answers a question. The
  filters' lines are the one page beside it.
- On the disk screen of `--show-disks` (ADR-0356) `Browser.Current` is null and nothing is selected or marked. Every action has to do nothing
  then; a disk is no `DiskItem`, so none can be given one.

## Folders

| Folder | Holds |
| --- | --- |
| root | `GduTui` (the loop), `GduTuiOptions` with `GduTuiColours`, `TuiSession` (what each key does, the pages, messages, quitting), `TuiMouse` |
| `Actions/` | One class per kind of key action, `KeyActionCatalogue`, the help's lines |
| `Actions/Deletion/` | Deleting and emptying the marked items or the selected one: the question, what is refused, the disk (`IDeletionFiles`, ADR-0204, ADR-0316), and with `--db` the database (`StartedDeletion`) and what changed since it was stored (`StoredItemCheck`, ADR-0328) |
| `Actions/Export/` | The export key (E): its dialog and writing the file (`IExportFiles`, ADR-0548) |
| `Actions/Trash/` | `D` (ADR-0545): `--trash-command`, the FreeDesktop trash (`ITrashFiles`), macOS's program; on Windows gdu has none. The question and state are `Deletion/`'s |
| `Actions/Launching/` | The shell, opening an item, and Ctrl+Z (ADR-0312) |
| `Actions/Marking/` | Marking items (space) and printing their paths after quitting (p) |
| `Actions/ItemInfo/` | The box about the selected item (i) and the keys the listing keeps while it is shown |
| `Actions/Filtering/` | The input lines of the name and type filters (ADR-0318); which items are left is `Listing/ListingFilters` |
| `Actions/Viewing/` | The file viewer (ADR-0313): the page, the lines held, the disk (`IViewedFiles`), `Compressed/` and `Wrapping/` |
| `Devices/` | The disk screen: its keys (`DiskScreen`), order and selection (`DiskBrowser`), table (`DiskTableView`) and the progress of a disk's scan |
| `Input/` | Bytes to keys and mouse reports (`KeyDecoder`), clicks of the reports (`MouseTracker`), movement keys |
| `Listing/` | What is listed (`DirectoryBrowser`) and how it is drawn (`ListingView`, `ListingRowFormatter`) |
| `Loading/` | The scan running beside the UI: its progress, stopping it, its preview (ADR-0560), and the box of `-f` |
| `Processes/` | Child processes (`IChildProcesses`); `Snip.ProgramStart` finds the program as Go does (ADR-0380) |
| `Screen/` | Cells, frames, colours and the escape sequences that draw them |
| `Terminal/` | The terminal taken and given back (`TerminalScreen`) |
| `Widgets/` | Boxes, dialogs, the text field and the theme |

## Adding a key

1. Measure what gdu does.
2. Write an `IKeyAction` in `Actions/` and add its line to `KeyActionCatalogue` (`merge=union`: one order-free line per key).
3. The help's ` (not ported)` mark, its ` (disabled)` marks and the keys in `snip --ai-help` go by themselves (`HelpLines`).

What an action does goes through `TuiSession` (ADR-0200):

| To | Use |
| --- | --- |
| Show something over the listing | `OpenPage` with an `IPage`, `ClosePage` when it is done |
| Ask, tell, complain | `Ask`, `ShowMessage` (2 seconds in the header), `ShowError` |
| Read a line of text | A page that holds a `TextField` |
| Run a program | `Machine.ChildProcesses`: `RunOnTerminal` inside `GiveTerminalBackWhile`, or `Run`, `Start` |
| Scan again | `Scan(NewScan(paths), onFinished)`, which leaves out what a chosen disk leaves out; then `List` a whole tree or `Browser.ReplaceCurrent` |
| Print after quitting | `PrintAfterQuitting` |
| Hold up q and Q | `GuardQuitting` |
| Remember something | `StateOf<T>()`: an action object is shared by every run, so it holds no state itself |
| Reach files | A constructor argument of the action, so that a test gives a fake |

- Pages get the keys from the top down until one takes the key, then the listing does. A page that takes Ctrl+C makes it end
  the UI at once. Ctrl+Z never goes to a page.
- Tab during a scan is the catalogue's `'\t'`, and Ctrl+Z its `'\u001a'`.
- The preview (`Loading/ScanPreview`) has its own `DirectoryBrowser` over a copy of the tree and takes every key but q, Q and
  Ctrl+C. A key it is to act on is added there, and only if it changes nothing.
- A page such as the name filter, which stays open while the listing has the keys, returns false for the keys it leaves.

## Licences (ADR-0003)

- gdu's `internal/tui` at v6.0.0: MIT, `Copyright 2020-2021 Daniel Milde <daniel@milde.cz>`.
- github.com/rivo/tview v0.42.0, whose layout, word wrap, dialogs and key handling are followed: MIT, confirmed from its
  `LICENSE.txt`, `Copyright (c) 2018 Oliver Kuederle`.
- github.com/gdamore/tcell v2.13.10, whose colour matching and colour depth rules are followed: Apache License 2.0,
  confirmed from its `LICENSE`; it has no `NOTICE` file.
- github.com/rivo/uniseg v0.4.7, whose line breaking rules `Actions/Viewing/Wrapping` follows: MIT, confirmed from its
  `LICENSE.txt`, `Copyright (c) 2019 Oliver Kuederle`.

Whatever ships this code must carry these notices and licence texts.
