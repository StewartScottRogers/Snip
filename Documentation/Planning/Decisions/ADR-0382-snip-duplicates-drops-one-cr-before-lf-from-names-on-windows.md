# ADR-0382 — snip duplicates drops one CR before LF from the names on standard input on Windows

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-886)

## Context

`snip duplicates` reads file names from standard input, one per line, and duff takes LF alone as the line's end. Windows programs
write CR LF, so on Windows every name kept a CR, no file was found and no duplicate reported. duff has no Windows build, so no
upstream program shows what is right there. A Windows file name cannot hold a CR; a Linux or macOS name can.

Measured on Windows, the bytes a shell sends to a program for names given to it:

| Shell | Line end | Outside ASCII | Byte order mark first |
|---|---|---|---|
| Windows PowerShell 5.1 | CR LF | `?` | no |
| the same, `$OutputEncoding = [Text.Encoding]::UTF8` | CR LF | UTF-8 | yes |
| the same, `$OutputEncoding = New-Object Text.UTF8Encoding $false` | CR LF | UTF-8 | no |
| the same at code page 65001 | CR LF | `?` | yes, even with no name |
| PowerShell 7.7 | CR LF for strings | UTF-8 | no, unless `$OutputEncoding` is `[Text.Encoding]::UTF8` |
| cmd.exe, from `echo` and `dir /b` | CR LF | the code page's bytes | no |

PowerShell also adds CR LF after a text that already ends in a line end, which makes an empty last line, and after the last NUL of
`snip find -0`. Between two programs cmd.exe passes the bytes on unchanged, and so does PowerShell 7.

## Decision

- **On Windows a line loses one CR before its LF, or at the end of the input.** One only: a second CR is reported as part of the name.
  An empty line is skipped without a word, as duff does.
- **On Windows the first line loses a byte order mark when no file has the name with it.** NTFS allows a name that begins with
  U+FEFF, and `snip find` can print one first, so the disk is asked. A name that is there but may not be read keeps its mark.
- **With `-0`, and on Linux and macOS, nothing is dropped.** The CR LF that Windows PowerShell 5.1 adds after the last NUL is then a
  name of its own, which gives one warning; every file is still compared.
- **A name ends at its first NUL on every platform,** as in duff: `read_path` stores the whole line, and everything after it
  treats the name as a C string. So `snip find -0 | snip duplicates` compares only the first file, without a warning, and a line that begins
  with NUL is skipped. Every argument ends at its first NUL too, since the .NET API and the MCP server can pass one and a command line cannot.
- **A failed name is reported as `duff: <name as given>: <reason>`,** with the reason once: duff's own text for a file that is
  not there or not permitted, else the system's text for its error number, not .NET's message, which repeats the full path.
- **The exit code stays 0 when every name fails.** duff's `main` ends in `exit(EXIT_SUCCESS)` after any search.

## What rests on reading duff's source

The NUL rule, the skipped empty name and the exit code are read from `src/duffutil.c`, `src/duffdriver.c` and `src/duff.c` at tag
0.5.2, and compared with a duff built from that tag in the Linux container (ADR-0195). The rules for Windows are Snip's own.

## Consequences

- Snip cannot repair a name whose letters were lost before it: `?` from Windows PowerShell 5.1, or the wrong letters when
  `[Console]::OutputEncoding` does not match what `snip find` wrote (UTF-8). In Windows PowerShell 5.1 set both to
  `New-Object Text.UTF8Encoding $false`. A UTF-16 file, which `>` writes in Windows PowerShell 5.1, is not read as names either, nor
  are letters outside ASCII from `dir /b` in cmd.exe before `chcp 65001`.
- `snip list --stdin` and `snip data --files` keep the CR on Windows, because the pinned eza and Miller do.

## Extended by BL-904: a name opens the file of exactly that name

Windows changes a name before it opens a file: it drops dots and spaces from the end, one dot from the end of a folder's name, and
takes `NUL` for a device. WSL, Git and a `\\?\` path can make files that keep such names. `snip duplicates` then read `a` for `a.` and
reported a file with no copy as a duplicate, which a script may delete. duff on Linux reads both files.

- **On Windows every path is opened behind `\\?\`,** where Windows changes nothing: `WindowsExactPath` first works out `/`, `.`, `..`,
  the current directory and the drive or share. The type, size, identity, first bytes, digest and `-t` all use it, for walks, arguments and
  names on standard input alike. It also reads real files named `NUL` or `CON`, and folders deeper than 260 characters. `\\?\`, `\\.\`
  and `\??\` paths may be given and are then treated the same.
- **The path printed is the one duff would print.** The prefix is never shown unless it was given.
- **A name that no file has is reported as not there, even when Windows would have found a neighbour.** `a.csv.` and `a.csv ` no longer
  read `a.csv`. Kept, that would report `a.csv` as its own copy when a list still names an `a.csv.` that is gone, and lose the only file.
  A list from `echo %%f >> list.txt` in a batch file ends every name in a space: write `>>list.txt echo %%f`.
- **A named stream, `a:s`, has no identity.** Windows gives it the identity of `a`, so two texts of one size counted as copies unread.
  `a::$DATA` is `a` itself.
- **`C:/` stays the drive's root.** Without its slash it is the drive's current directory. A walk of `C:` prints `C:name`, because
  `C:/name` is another file.
- **What stays as it is:** the same file given by two names, such as `a` and `A`, an 8.3 short name or a hard link, is still a cluster
  without `-p`, as in duff. A folder with case-sensitive names needs no rule: Windows itself finds the exact name there. That was not
  measured, because making such a folder needed administrator rights.

A script that deletes what `snip duplicates` prints must use exact names too: `del a.` and `Remove-Item a.` delete `a`. Put `\\?\` before
the full path.
