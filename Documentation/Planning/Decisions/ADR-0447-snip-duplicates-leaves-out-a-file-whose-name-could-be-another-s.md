# ADR-0447: snip duplicates leaves out a file whose name could be another file's

- Status: Accepted
- Date: 2026-12-25
- Decided by Claude under Stewart's delegation (BL-964)

## Context

A name on Linux is any bytes but `/` and NUL, and .NET reads a byte that is not UTF-8 as U+FFFD, which is a letter a name can hold too. With
`bad` + `FF` holding `1111` beside `bad` + U+FFFD holding `2222`, `snip duplicates -r` read the second file twice, reported two copies, and `-re`
named it as the one to delete. duff 0.5.2 works on bytes and reports nothing. A script that deletes what `-e` prints would lose the only copy.

The name is lost in four places: reading a directory, reading arguments, reading standard input, and writing. .NET also works out the full path of a
relative one from the working directory, so in a folder that is not named in UTF-8 it opens the files of the folder beside it (measured in `snip view` and `snip data`).
Text from another program is no better: `snip find` writes the same bytes for both files, so even a U+FFFD that arrives as valid UTF-8 can stand for another name.
On Windows a name can hold half a surrogate pair, which becomes U+FFFD in a pipe.

## Decision

**No file is opened, compared or printed under a name that is, or could be, another file's.** In doubt it is left out with a warning.

- **A name from a directory is certain,** because directories are read by their bytes (`UnixFiles.NamesIn` of `Snip.UnixPaths`, used as it is). A
  name that is not valid Unicode cannot be printed yet, so it is left out before the disk is asked about it, and a folder with all it holds:
  `duff: d/bad\xFF is a name that is not valid Unicode; skipping` (`\uD83D` for half a pair on Windows). A real U+FFFD in a name found this way is listed.
- **A name given as text is certain unless it holds U+FFFD** or half a surrogate pair, anywhere in the path. This goes for arguments, standard input, with `-0`
  too, the .NET API and the MCP server, on every platform: `duff: d/bad<U+FFFD> is a name that may stand for another file's, because it holds U+FFFD; skipping`.
- **Files are opened by their bytes off Windows** (`UnixFiles.OpenFile`), so a relative path stays below the working directory itself.
- **`-q` silences these warnings and the exit code stays 0,** as for every other file duff skips.
- A link is printed under its own name and read as what it leads to, whatever that is called: the system follows it.
- Two paths are the same file by device and inode, which the system gives for the path's bytes. That needed no change.

Comparing such a file without printing it was rejected: `%n` would not match the names below it, and with `-e` nobody could tell which copy was kept. Reading the bytes of
arguments with `ProcessArguments` was left to BL-963: it cannot vouch for a name that another program wrote.

## Consequences

- A file really named with U+FFFD must be found with `-r` on the folder above it; given by name it is left out. Such names are what a bad unpacking leaves behind.
- duff lists these files. BL-963 brings them back once BL-744 has decided how their bytes are written; `UncertainName` is then the one place to change.
- **macOS** (not measured here): APFS refuses a name that is not UTF-8, so only a disk of another kind can hold one, and then the rule is the same. APFS opens a name in another
  letter case or in another Unicode form of an accent. That is the same file under two names, a cluster without `-p`, as in duff and as `a` and `A` are on Windows (ADR-0382).
- A file system that itself changes names, such as a network or FAT disk that shows `?` for a letter it cannot give, does so before any program sees them. duff has the same
  names there. Not measured.
- A line feed in a name still looks like two names without `-0`, as in duff.
