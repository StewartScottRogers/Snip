---
id: BL-543
title: Port gdu's name and type filters (/, T) into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Filtering, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Filtering, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/DirectoryBrowser.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Listing/DirectoryBrowserTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/ListingView.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Listing/ListingViewTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/ListingFilterKind.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/ListingFilters.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Listing/ListingFiltersTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/FooterLayout.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/UsageBar.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Listing/UsageBarTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Widgets/TextField.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Widgets/TextFieldTests.cs, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-543 — Port gdu's name and type filters (/, T) into snip disk's terminal UI

## Goal

/ filters the listing by name and T by file extension while typing, as gdu 6.0.0 does.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. gdu's footer names the filters in force, the time filter (--since and the rest) included: port that text too.

## Acceptance criteria

- [x] Tests pin the input line, the rows and footer while filtering, clearing it, and the footer under --since.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `touches` widened: the filters and the footer widths are classes of their own beside `DirectoryBrowser` and `ListingView`; `UsageBar` needed a limit, because a filter with an ignored row can make very long bars; `TextField` needed the keys and the scrolling of tview's field; the guide, `Gdu.md` and ADR-0318 describe it.
- Decisions and what gdu does: ADR-0318.
- Compared with the pinned gdu 6.0.0 on Windows only, with the same keys in a pseudo-terminal: rows, footer and cursor, and in some runs the footer's colours. The same: both filters alone and together, letter case and pattern characters, nothing left, Enter, Tab and Escape, entering and leaving a directory, sorting, ignored rows, two directories as roots, a file as the root, `--since`, scrolling of the field, and widths of 5, 60, 80 and 200 columns. gdu lost keys now and then on the loaded computer, so runs that differed were repeated. The longest type filter run never came through whole: its last difference, a space gdu did not get, was the same in both when typed by itself three times.
- Different, with the cause known: the path's line break on a narrow screen (BL-574), a line feed and a typed U+0301 (BL-766), "Selected items" in the footer (BL-765), the 512 bytes of an unreadable directory, which a file among several roots is (BL-598), and check marks that gdu leaves on the screen after opening a line (ADR-0318).
- Marks (BL-539 landed first): every change of a filter's text, and closing it, clears them, for `T` as for `/`; both were measured. `d` and `e` with a marked item hidden by a filter were not pressed in gdu; a unit test pins that Snip leaves that item alone.
- Not compared: Linux and macOS, and the unit tests' rows that come from gdu's source alone.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 1267dd6d 96de3cbe.
- 2026-12-23: Doing -> Done. / and T filter the listing as gdu 6.0.0 does (ADR-0318). Affected tests, format and the quality gates of Snip.Gdu.Tui.UnitLibrary pass. Compared with gdu on Windows; the known differences are under Notes.
