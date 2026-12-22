# Snip.Gdu.Tui.UnitLibrary

gdu 6.0.0's terminal UI behind `snip disk`: the directory listing, its keys, dialogs and the progress of a scan (ADR-0196).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- The pinned gdu 6.0.0 decides every text, colour and position: measure it in a pseudo-terminal before pinning one.
- `GduTui` is the entry: `Scan` and `Browse` run until the user quits and give a `GduTuiOutcome`. What is printed after
  that is `Snip.Gdu`'s (`GduTuiRun`).
- The machine comes in through `TuiMachine`. Nothing else here touches the terminal, the environment or the clock.
- All of the UI runs on one thread; only the scan runs beside it, and is asked for its progress and result.
- File names go through `StyledText.Append`, which drops control characters: never write a name to the terminal any
  other way.

## Folders

| Folder | Holds |
| --- | --- |
| root | `GduTui` (the loop), `TuiSession` (what each key does, the pages, messages, quitting) |
| `Actions/` | One class per kind of key action, `KeyActionCatalogue`, the help's lines |
| `Input/` | Bytes to keys (`KeyDecoder`), movement keys |
| `Listing/` | What is listed (`DirectoryBrowser`) and how it is drawn (`ListingView`, `ListingRowFormatter`) |
| `Loading/` | The scan running beside the UI: its progress, and stopping it |
| `Screen/` | Cells, frames, colours and the escape sequences that draw them |
| `Terminal/` | The terminal taken and given back (`TerminalScreen`) |
| `Widgets/` | Boxes, dialogs and the theme |

## Adding a key

1. Measure what gdu does.
2. Write an `IKeyAction` in `Actions/` and add its line to `KeyActionCatalogue` (`merge=union`: one order-free line per key).
3. The help's ` (not ported)` mark goes by itself. Update `GduAiHelp` in `Snip.Gdu`.

## Licences (ADR-0003)

- gdu's `internal/tui` at v6.0.0: MIT, `Copyright 2020-2021 Daniel Milde <daniel@milde.cz>`.
- github.com/rivo/tview v0.42.0, whose layout, word wrap, dialogs and key handling are followed: MIT, confirmed from its
  `LICENSE.txt`, `Copyright (c) 2018 Oliver Kuederle`.
- github.com/gdamore/tcell v2.13.10, whose colour matching and colour depth rules are followed: Apache License 2.0,
  confirmed from its `LICENSE`; it has no `NOTICE` file.

Whatever ships this code must carry these notices and licence texts.
