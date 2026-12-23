# ADR-0275 — snip list prints its own help text, version line and two messages

- **Status:** Accepted; carries out ADR-0270's third choice, and amends ADR-0002 for the texts below, ADR-0225 for the heading of its closing block, and ADR-0047 and ADR-0055 for the messages they quote
- **Date:** 2026-12-23
- **Decided by:** Stewart, for the help text (ADR-0270) and, on 2026-12-23, for eza's other messages; the wording by Claude under Stewart's delegation (BL-682, BL-689)

## Context

`snip list --help` printed eza 0.23.5's help text word for word. eza is under the EUPL-1.2, and `Eza.md` says nothing of eza ships
in Snip. Looking for other sentences of eza's found the first line of `--version`, the message for `-T` with `-aa`, the heading of the
block that closes a listing with unreadable directories, and several messages in the options, render and code libraries.

## Decision

- **The help text is Snip's own.** `SnipListHelpText` was written from `EzaOptionTable`, from what the `Snip.Eza` libraries do and from
  their tests. The old text was deleted without being read, but for its first line and its `--no-git` line, which a unit test
  quoted. The sections and their order are Snip's too.
- **It stands beside the option table**, in `Snip.Eza.Options`, and takes each option's names, value name and possible values from
  it. A unit test fails when an option of the table has no description, or the text lists one the table lacks, on either platform.
- **Its usage line names `snip list`**, not `eza`, since the text describes `snip list`. clap's error messages keep `eza`.
- **The first line of `--version` is Snip's own.** The version and address below it are facts and stay as eza prints them.
- **The `-T -aa` message and the closing block's heading are reworded.** Exit codes, streams, the paths listed and the
  `Permission denied: PATH - code: 13` lines stay eza's.
- **clap's and Rust's messages stay**, as they are not eza's. So does `+<CUSTOM_FORMAT>` among clap's possible values, a label like an option's value name.
- **eza's other messages are reworded too (BL-689):** the four refusals of strict mode; a `COLUMNS`, `EZA_GRID_ROWS` or `EZA_ICON_SPACING`
  that is not a whole number; the advice below a refused `--time-style`; and the line `--code` prints when it counts nothing. Each says
  which option or variable is wrong, its value and what to change. Exit codes and streams stay eza's, as do Rust's reason at the end
  of the message for a variable and clap's lines around the advice.
- **One fact differs from eza's messages on purpose.** Strict mode without `--long` says that `--long` is missing, which is what eza
  checks, and names no option that was not given. A bad value read from an `EXA_` variable
  names that variable, as eza does (measured); before, `snip list` named `EZA_ICON_SPACING` for `EXA_ICON_SPACING`.
- **Nothing else is a sentence of eza's.** Every text in the `Snip.Eza` libraries was looked through once. What remains is
  interface: the headings of the `--long` and `--code` tables, git status letters, unit names and the lines named above.

## Consequences

- A script that compares these texts with eza's sees a difference; one that reads exit codes, streams or the version number does not.
- The differential tests of the reworded messages compare exit codes and streams, not words. The one for the help text compares the options both help texts list, by name, and the rest of `--version`. It never prints either help text.
- A new option needs a line in `SnipListHelpText`, and a change in what an option does needs its description changed.
- eza's texts stay in git's history, which is not rewritten (ADR-0270).
