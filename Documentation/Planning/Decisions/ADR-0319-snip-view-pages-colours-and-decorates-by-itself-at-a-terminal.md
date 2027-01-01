# ADR-0319: snip view pages, colours and decorates by itself at a terminal

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-555)

## Context

`snip view` behaved as bat does with standard output not a terminal, wherever it wrote (ADR-0044). At a terminal bat chooses
paging, colour, decorations, wrapping and tab width by itself. bat 0.27.0 was measured in a pseudo-terminal on Linux and in a
pseudo-console on Windows; Bat.md holds the results.

## Decision

- `TerminalState` holds everything those choices depend on besides the options: whether output is a terminal, whether input is one,
  the width, and `NO_COLOR`. `BatRun` asks once, and `BatSettings`, `BatPaging` and `BatHelp` read it.
- Output is a terminal only when the command writes to the process's own `Console.Out`. The .NET API and the MCP server give
  writers of their own, so for them nothing changes and no pager starts. The question stays in `IPagerProcesses.IsTerminal`, where
  the pipe of an MSYS terminal can be added (BL-742).
- **Automatic paging is not a refusal.** Where `SideEffectGate` refuses programs, output that would be paged by itself is printed
  instead, as the help already was (ADR-0213). `--paging=always` is still refused.
- The pager is found on the `PATH` only, never in the current directory of Windows, and is started without a shell. With no less, as
  is usual on Windows, bat's warning goes to standard error and the text to the terminal, exit 0.
- **What a file holds reaches the terminal as it is**, escape sequences and control characters included, also with `-pp`: bat passes
  them through, and so does `cat`. `-A` draws them, `--sanitize=auto` replaces them, and a binary file's content is held back.
  A file's **name** is different: bat shows its control characters as `^[` or `\u{9b}` in the header, the warning and the errors,
  and `snip view` now does so everywhere, piped or not.
- On Windows the console is told to act on escape sequences before anything is written, as bat does. The code is a copy of the one in
  Snip.Gdu, since one port cannot use another (ADR-0004). ADR-0450 replaced both: snip does it once, when a colour is written.
- With no width, or one of 0, the width is what bat's console library says: 80, and 79 on Windows.

## Consequences

These differ from bat at a terminal:

- `--pager=builtin` (also from `BAT_PAGER`) is not ported, so it now ends with exit 2 without `--paging=always` too (BL-554). Ported since: ADR-0535.
- The help and `cache` help are not laid out again for a terminal narrower than 100 columns, and an error in the command line is
  not coloured (BL-775).
- On Windows, characters outside the console's code page show as `?` (ADR-0141, BL-774). Paged and redirected output is not affected.
- A terminal that tells its columns but 0 rows counts as 80 columns in bat; `snip view` uses the columns.
