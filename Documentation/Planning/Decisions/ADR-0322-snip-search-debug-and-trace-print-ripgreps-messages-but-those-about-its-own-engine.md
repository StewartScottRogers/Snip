# ADR-0322: snip search --debug and --trace print ripgrep's messages, but those about its own engine

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-482)

## Context

`snip search` refused `--debug` and `--trace` (ADR-0176), although rg itself says "Running with --debug will show why files are
being skipped." Each message of rg 16.0.0 is `rg: LEVEL|module|file:line: text`, where the file and line are of rg's own Rust source.
Measured on the pinned rg, Windows x64 and Linux x64, and read in its source (MIT, ADR-0003):

- The last of `--debug` and `--trace` wins. `--no-messages` and `--no-ignore-messages` do not touch these messages.
- What became of the config file is told only when the command line itself has the option, not when the config file does.
- For each entry that a rule skips or keeps, rg prints the Rust value of the rule: the ignore file with the line and the glob made of
  it, the file type with its globs, the `-g` glob, or `Hidden`. A path is printed raw; in the value of a rule, quotes, backslashes,
  control characters and combining marks are escaped.
- No message gives a timing. One gives file times: a link or named pipe that is left out is followed by its whole metadata.

## Decision

- **The start of a line is printed as rg prints it, Rust file and line included**, with rg's separators on each platform. It is what
  makes the text equal to rg's, and what a search on the web for the message finds. `LogSource` lists each one.
- **These messages are left out**, because what they tell of does not exist in Snip or should not be told:
  - `globset`, `grep_regex` and `grep_searcher`: how rg's own engines plan a search (literals, memory maps, buffers, encoding marks).
    Snip searches with .NET's, so the messages would be untrue.
  - `rg::flags::hiargs` lines 1456 and 1461, the hostname and WSL prefix for hyperlinks. The hostname names the computer in a log that people
    paste into bug reports. Line 400, about PCRE2 after a failed Rust pattern, tells of rg's engines again.
  - `grep_cli` line 235, how standard input was judged to be readable. The answer itself is printed, in line 1164.
- **`failed to pass haystack filter` ends there.** rg goes on with the Rust values of the file's type and metadata, times included.
- Without either option there is no `RipgrepLog` at all, and nothing is worked out for one.
- `Snip.Ignore` gets one addition, `IgnoreDirectory.FindDecidingRule`: the hub cannot learn from outside which line of which file
  decided. A rule keeps its file's path, which it shares with the file's other rules. `Match` asks the same method.
- Which ignore files were read is seen by a file system around the real one, used only for the log.

## Consequences

- Three things that rg does without either option came out of the comparison and are now the same. On one thread the
  `--ignore-file` files are read, and their problems reported, before the pattern is. Bad lines above the search roots are reported
  again when rg reads those files again, or not at all when no option needs them (`--no-ignore-parent --no-ignore-vcs`), which had made
  the exit code 2. And `-E` is checked where it is parsed, so a bad one is found before any message, and also with `--version`.
- On several threads the order of the messages varies, as in rg; each is one write, so lines stay whole. rg can then also read, and
  name, the files above two roots twice; Snip names them once.
- On Linux a byte of a path that is not UTF-8 is `\xFF` in rg's rule values. .NET has already made it U+FFFD.
- A character that a Unicode version newer than Rust's or .NET's assigns can be escaped in one and not in the other.
- The .NET API and the MCP server give the messages as the text of standard error, as they do all others.
