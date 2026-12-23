# ADR-0275 — snip list prints its own help text, version line and two messages

- **Status:** Accepted; carries out ADR-0270's third choice, and amends ADR-0002 for the texts below and ADR-0225 for the heading of its closing block
- **Date:** 2026-12-23
- **Decided by:** Stewart for the help text (ADR-0270); the rest by Claude under Stewart's delegation (BL-682)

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
- **clap's and Rust's messages stay**, as they are not eza's. eza's other messages are a task of their own (BL-684).

## Consequences

- A script that compares these texts with eza's sees a difference; one that reads exit codes, streams or the version number does not.
- The differential test compares the options both help texts list, by name, and the rest of `--version`. It never prints either help text.
- A new option needs a line in `SnipListHelpText`, and a change in what an option does needs its description changed.
- eza's texts stay in git's history, which is not rewritten (ADR-0270).
