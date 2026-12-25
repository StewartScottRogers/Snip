# ADR-0057: eza's sorting and filtering are a stable sort and a filter over entry records

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-094)

## Context

`Snip.Eza.Sorting` must filter and order a directory's entries as eza 0.23.5 does. eza is EUPL-1.2, so the
rules below come only from the pinned Windows binary's behaviour, measured on a fixture of files, directories,
symbolic links, hidden names and natural-number names.

## Decision

- **Entries are records.** `EzaEntry` pairs a name with `Snip.Eza.Metadata.EntryMetadata` and says whether a
  link points at a directory. The library never touches the disk; the command (BL-097) reads entries, prepends
  `.` and `..` when `EzaEntryFilter.ListsDotEntry` says so (`-aa`), and filters before it sorts.
- **The sort is stable, and `-r` reverses the comparison, not the list.** Measured: entries that tie (equal
  size, equal time, `none`) keep directory order under `-r` as well, and `--group-directories-first`/`-last`
  is applied after the sort and is not reversed. `age` is newest first with ties in directory order, so it is
  its own comparison, not `date` reversed.
- **Names compare in natural order** (white space skipped, digit runs by value, a run starting with `0`
  digit by digit, so `a001 < a01 < a1`); `name` lower-cases characters, `Name` compares code points;
  `.name`/`.Name` drop one leading dot. `size` uses the entry's own length (Windows gives large directories a
  non-zero length, which is why `.`, `..` and a full directory sort after files). `ext` sorts names with no
  extension first; a directory has no extension, a dotfile's extension is its whole name after the dot; the
  extension compares case-insensitively for both `ext` and `Ext`, and ties go to `name` or `Name`.
  `type` puts directories, then files, then links, each by `Name`; pipes, sockets and devices (not measurable
  on Windows) follow in that order.
- **`inode`** is listed in eza's `--help` on both platforms, but its Windows build refuses it (`invalid value
  'inode'`) and leaves it out of the possible values; its Linux build takes it, lowest inode first, hard links to
  one file in directory order, also with `-r` (BL-301, measured). The option parser is told which build to follow;
  macOS, for which eza publishes no binary, follows Linux.
- **Hidden entries:** on Windows eza hides a name starting with `.` or `_` and an entry with the Hidden
  attribute (measured); on Linux and macOS a name starting with `.` (not measurable here; matches eza's
  documentation of dotfiles). `-A` is `-a`.
- **Kind filters:** `-D` keeps directories, `-f` everything else; with `--show-symlinks` each also keeps links
  to what it keeps; `--no-symlinks` drops links; `-D` with `-f` keeps everything, `--no-symlinks` included
  (measured). ADR-0443 has the other combinations, and what `-R` and `-T` change.
- **`-I` globs** are hand-built: case-sensitive, matched against the name only, `*`, `?`, `[set]`, ranges,
  `[!set]`, `\` escapes; braces are literal and `[^set]` is a set holding `^` (measured). `Shared/Globset` is
  not used because its brace and `^` behaviour follow ripgrep and fd, not eza.
- **`--git-ignore`** asks a predicate the command supplies from `Snip.Ignore`, so this library takes no
  dependency on the shared ignore layer.

## Consequences

The command composes filter then sort per directory. Differential cases (BL-098) pin these orders end to end.
