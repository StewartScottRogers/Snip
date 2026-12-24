# ADR-0344 — snip list keeps the directory's own order off Windows for entries that sort alike

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-644)

## Context

ADR-0057 records that eza's sort is stable, so entries that tie keep the order the directory gave. ADR-0074 then had
`FileSystemDirectorySource` sort every directory by name before the sorts saw it, so `snip list -s none` printed names in order and
`-s size` ordered equal sizes by name. eza is EUPL-1.2, so its source is never read (ADR-0003): everything below was measured by
running the pinned eza 0.23.5 on Linux x86_64, on overlay and tmpfs file systems, and on Windows.

## Decision

- **Off Windows `FileSystemDirectorySource` gives entries in the order the operating system does**, the order of `ls -U`. This
  replaces ADR-0074's ordinal name order there. With `-s none` that order is printed; with `size`, `date` and `age` it is the order
  of entries that tie, and with `name` that of names that differ only in case. `-T`, `-R`, `-a` and `-l` use it for every
  directory, and `--group-directories-first` keeps it within each group.
- **Off Windows `-r` leaves the tied entries of a listing in that order, but reverses them in a tree and in the order `-R` walks into
  directories**, whose own listings keep it. This is what eza does at every depth; `EzaWalkOptions.ReversesTies` asks for it.
- **On Windows the ordinal name order stays**, so output there is unchanged, `-T -r` and `-R -r` included. eza keeps the directory's
  order there too, and NTFS orders names without regard to case (`a b B1`, where ordinal order gives `B1 a b`), so the two still
  differ; BL-804 closes that. It also covers FILE arguments that tie, which eza lists in reverse command-line order with `-r`.
- macOS, for which eza publishes no binary, follows Linux.

## Consequences

The order of tied entries depends on the file system, so a test compares it with what the directory itself gives, or has eza and
`snip list` list one tree, and never pins a list. `.` and `..` under `-aa` are still put first, or last with `-r`, where eza sorts
them with the other entries; BL-805 closes that.
