# fd (`snip find`)

Upstream: <https://github.com/sharkdp/fd>, pinned at v10.5.2 in `UpstreamVersions.json`.

## Licence

fd is dual-licensed, `MIT OR Apache-2.0`, confirmed at tag v10.5.2 on 2026-12-16 from:

- `LICENSE-MIT`: "Copyright (c) 2017-present The fd developers".
- `LICENSE-APACHE`: Apache License 2.0, "Copyright 2017-2020 fd developers".
- `Cargo.toml`: `license = "MIT OR Apache-2.0"`.
- `README.md`, "License": "distributed under the terms of both the MIT License and the Apache
  License 2.0".

The repository root has no `NOTICE` file at that tag. GitHub's detection names only Apache-2.0.

Snip takes fd under the MIT licence, the same licence as Snip's own code. The attribution this
requires is in `Original/Fd/Snip.Fd.UnitLibrary/CLAUDE.md`.

### The crate behind option suggestions

clap 4.6.7 picks the "similar argument" it suggests with the `strsim` crate. fd 10.5.2's `Cargo.lock` pins it at 0.11.1, the version
the pinned `fd.exe` names. Licence confirmed on 2026-12-23 (BL-643): **MIT**, "Copyright (c) 2015 Danny Guo", "Copyright (c) 2016 Titus
Wormer", "Copyright (c) 2018 Akash Kurdekar", from `LICENSE` and `Cargo.toml` in
<https://static.crates.io/crates/strsim/strsim-0.11.1.crate>, whose SHA-256 equals the lock file's checksum.

Whether Snip holds its code is **not known**: `JaroSimilarity` in `Snip.Fd.Options` follows the crate's `generic_jaro` step for step (the
same search range, match flags and halved transpositions), and neither BL-006, ADR-0016 nor the commit says whether the source was
read. Its notice is therefore in `THIRD-PARTY-NOTICES.txt`.

### The crate behind the configuration directory

fd 10.5.2 finds the directory of its global ignore file with the `etcetera` crate, which its `Cargo.lock` pins at 0.11.0. Its licence
is **MIT OR Apache-2.0**, from `Cargo.toml` and `LICENSE-MIT` in <https://static.crates.io/crates/etcetera/etcetera-0.11.0.crate>, and
[Bat.md](Bat.md) records it already. Its `base_strategy` source was read on 2026-12-23 (BL-452) and `FdGlobalIgnoreFiles` follows its
rule, so its notice in `THIRD-PARTY-NOTICES.txt` names `snip find` too.

### The crate behind the colours

fd 10.5.2 chooses each result's colour with the `lscolors` crate, which its `Cargo.lock` pins at 0.21.0. Its licence is **MIT OR
Apache-2.0**, confirmed on 2026-12-23 (BL-583) from `Cargo.toml`, `LICENSE-MIT` and `LICENSE-APACHE` in
<https://static.crates.io/crates/lscolors/lscolors-0.21.0.crate>, whose SHA-256 equals the lock file's checksum.
Its source was read after that, and `FdColourTable` and `FdColourStyle` follow its rules (ADR-0324), so `THIRD-PARTY-NOTICES.txt`
holds its notice.

### The crate behind `-t x`

fd 10.5.2 asks the `faccess` crate, which its `Cargo.lock` pins at 0.2.4, whether an entry is executable. Its licence is **MIT**,
"Copyright 2020 Thomas Hurst", confirmed on 2026-12-25 (BL-786) from `LICENSE.txt` and `Cargo.toml` in
<https://static.crates.io/crates/faccess/faccess-0.2.4.crate>, whose SHA-256 equals the lock file's checksum. Its source was read
after that, and `WindowsFdEntryTypeReader` and `UnixFdEntryTypeReader` follow its rules (ADR-0445), so `THIRD-PARTY-NOTICES.txt` holds
its notice.

## How the port is made

**The port may read fd's source** and translate it to C#. ADR-0003 asks for the licence to be
confirmed first, and it is, above; the MIT licence allows a derived work that keeps its copyright
and permission notice. The fd 10.5.2 binary, not the source, decides what the correct output and
exit codes are (ADR-0002).

## Options of the first slice

Measured on 2026-12-16 with the pinned fd 10.5.2 release (`fd.exe`, Windows x64, from the cache
`Get-UpstreamBinaries.ps1` fills), output to a pipe, on a git repository holding `src/main.rs`,
`src/sub/lib.rs`, `docs/readme.md`, `data.json`, `.env`, `.hidden/secret.rs`, `ignored/skip.rs` and
a `.gitignore` of `ignored/`. fd prints results in walk order, which is not stable; the lists below
are sorted. The run inherited `MSYSTEM` from Git Bash, so fd printed `/` as the separator on
Windows (fd uses `\` there otherwise); on Linux and macOS it is always `/`.

With no option, fd prints every entry below the current directory, relative and without a `./`
prefix, directories with a trailing `/`, leaving out hidden entries and those a `.gitignore`
ignores, and exits 0.

| Option | fd 10.5.2 behaviour | Exit codes |
|---|---|---|
| pattern | A regular expression matched against the file name (not the path): `main` gives `src/main.rs`; `^lib\.rs$` gives `src/sub/lib.rs`. Smart case. | 0 with or without a match (`zzz` prints nothing, exits 0). An invalid regex (`(`) prints `[fd error]: regex parse error:` and the parser's message, with a note suggesting `--fixed-strings`, `--exact` or `--glob`, to stderr: exit 1. |
| `-e` | Only files with that extension: `-e rs` gives the two `.rs` files. A leading dot and case are ignored (`-e .RS` gives the same). Directories are left out. | 0 |
| `-t` | Only entries of that type: `-t f` files, `-t d` directories (with trailing `/`). Takes `file`, `directory`, `symlink`, `block-device`, `char-device`, `executable`, `empty`, `socket`, `pipe` and their one-letter forms. | 0. An unknown type (`-t q`) prints clap's `error: invalid value 'q' for '--type <filetype>'` with the possible values: exit 2. |
| `-H` | Hidden entries too: adds `.env`, `.gitignore`, `.hidden/`, `.hidden/secret.rs` and the whole `.git/` directory. Ignored entries stay out. | 0 |
| `-I` | Entries a `.gitignore` ignores too: adds `ignored/` and `ignored/skip.rs`. Hidden entries stay out. | 0 |
| `-d` | Descend at most that many levels: `-d 1` gives `data.json`, `docs/`, `src/`. | 0. A non-number (`-d x`) prints `error: invalid value 'x' for '--max-depth <depth>': invalid digit found in string`: exit 2. |
| `-a` | Absolute paths: `-a main` gives `<fixture>/src/main.rs` from the drive root. | 0 |
| `-0` | Each result ends in NUL instead of a newline; and, as with `-x`, the results keep the `./` prefix: `-0 -e md` writes `./docs/readme.md` then NUL. | 0 |
| `-g` | The pattern is a glob matched against the whole file name: `-g '*.rs'` gives the `.rs` files; `-g main` matches nothing (`main.rs` is not `main`). | 0 |
| `-x` | Runs the command once per result, in parallel, with the path (with its `./` prefix) appended when no `{}` placeholder is given: `-e md -x cmd /c echo X` prints `X ./docs/readme.md`. Output order across results is not stable. | 0 when every command exits 0; 1 when any command fails (`-x cmd /c exit 3` exits 1, not 3). |

Errors common to every option: an unknown option (`--nope`) prints clap's
`error: unexpected argument '--nope' found`, a tip naming a similar option and the usage line:
exit 2. A search path that is not a directory prints
`[fd error]: Search path "nosuchdir" is not a directory.` and, when no path is left,
`[fd error]: No valid search paths given.`: exit 1.

## Patterns

`-s`, `-i`, `-g`, `--regex`, `-F`, `--exact`, `--and` and `-p` say how the patterns are read and what they are matched against. Measured on
2026-12-24 (BL-929) with fd 10.5.2 on Windows. What is said of Linux and macOS alone was read in fd's source.

- **Several patterns:** `--and <pattern>`, repeatable, adds one, and an entry must match them all. The next argument is always the value, even
  `-F` or `--`. All are read in the same way. Of several that are not valid, the first `--and` one is reported, and the positional one last.
- **Letter case:** `-s`/`--case-sensitive` and `-i`/`--ignore-case` undo each other, the last one given wins. With neither, one capital letter in
  one pattern makes all of them case-sensitive. In a regular expression only a letter meant literally counts (`\D` does not); in every other
  syntax each character does. Capitals are Unicode's, so `Ⅳ` is one.
- **Syntax:** `--regex` and `-g`/`--glob` undo each other, the last one given wins, but `--regex` undoes neither `-F` nor `--exact`.
  `-F`/`--fixed-strings` (alias `--literal`) finds plain text anywhere, `--exact` only as the whole name. `-g`, `-F` and `--exact` refuse each
  other: `error: the argument '--glob' cannot be used with '--exact'`, exit 2; when all three are given, the first is said to conflict
  `with:` the two others, each on a line of its own.
- **Empty patterns:** an empty one matches everything, but with `--exact` nothing.
- **Globs** match the whole name or path. `*` and `?` do not match a separator, a class does, and `**` crosses them. On Windows a `\`
  in a glob is a separator too, so it escapes nothing; within `[...]` it matches nothing.
- **`-p`/`--full-path`:** matches the absolute path, with the separators as they were given and `\` on Windows for the rest. It is the working
  directory and the result's path joined, and only a leading `./` is dropped: `..`, a later `.` and a `/` stay. How the result is printed
  (`--strip-cwd-prefix`, `-0`, `--path-separator`) changes nothing. On Windows a path below a drive's current folder is not joined, so below `Z:` it is
  `Z:sub\b.rs`, unless `-a` is given. `-e` still looks at the file name.
- **A path as the pattern:** without `-p`, a pattern that holds a `/`, or on Windows a `\` and names a directory, is refused with exit 1:
  `[fd error]: The search pattern 'a/b' contains a path-separation character and will not lead to any search results.` and advice. The check comes
  after the search paths' and before those of `--path-separator`, the time options and the patterns. `--and` patterns are checked only when there is a positional one as well.
- **Only hidden names:** on Linux and macOS, without `-H`, a regular expression that starts with `^\.`, and a glob or `--exact` text that starts
  with a dot, are refused with exit 1: `The pattern(s) seems to only match files with a leading dot, but hidden files are filtered by default.`
  and advice. On Windows they find nothing and exit 0.

## Help and version

Measured on 2026-12-23 (BL-795) with fd 10.5.2 on Windows x64 and Linux x64, not on macOS. ADR-0338 has the rules for width and colour.

| Command line | fd 10.5.2 |
|---|---|
| `-h`, `--help` | The summary (38 lines on Windows at 98 columns), or the full help (386 lines); exit 0, nothing searched or run. Linux adds `-o`, `--owner`. |
| `-V`, `--version` | `fd 10.5.2`, never coloured; exit 0 |
| `-hV`, `-Vh`, `--help -h`, `--version --help` | The first one given |
| `--help --nope`, `-hz`, `--help -e` | The help: nothing after it is read |
| `--nope --help`, `-zh`, `-d x --help`, `x "" --help` | The error of what stands before it; exit 2 |
| `-e --help` | `a value is required for '--extension <ext>'`; exit 2 |
| `-x echo ; -X echo ; --help` | The help: options that conflict are only refused when the whole line was read |
| `-- --help`, `-x echo --help` | A pattern; an argument of `echo` |
| `--help=x`, `--help=` | `unexpected value 'x' for '--help' found; no more were expected`; exit 2. `-h=x` prints the summary. |
| `--help` into a pipe whose reader has gone, or onto a full disk | Exit 0, no message |

## The user's own ignore files

fd reads two ignore files for the user rather than for a directory. `FdGlobalIgnoreFiles` finds them. Measured on 2026-12-23
(BL-452) with fd 10.5.2 on Windows and on Linux, each run with a home and configuration directories of its own.

| File | Where fd looks | Applies |
|---|---|---|
| git's global excludes file | The first `excludesFile` in the files ADR-0013 lists, else `git/ignore` in `XDG_CONFIG_HOME` or `~/.config`. `[include]`, `[includeIf]` and the repository's own configuration are not read. | Inside a repository |
| fd's own, `fd/ignore` | Windows: in `APPDATA`. Elsewhere: in `XDG_CONFIG_HOME` when that is a full path, else in `~/.config`. | Everywhere |

- The home directory is `USERPROFILE` on Windows and `HOME` elsewhere; when that is empty or not set, the one the system has for the
  account, and none for a user without an account.
- Precedence, highest first: `.fdignore`, `.ignore`, `.gitignore`, `.git/info/exclude`, git's global excludes file, `fd/ignore`.
- `-I` and `-u` turn both off, `--no-ignore-vcs` only git's and `--no-global-ignore-file` only `fd/ignore`. `--no-require-git` applies
  git's outside a repository too.
- A file that is missing, a directory, a named pipe or a device is passed over in silence and never opened.
- git's file never causes a message. `fd/ignore` causes one when exactly one thing is wrong with it (a bad line, or it cannot be
  read), with or without `--show-errors`: `[fd error]: Malformed pattern in global ignore file. <path>: line 2: error parsing glob
  'a{': ...`. With two bad lines fd says nothing. The other lines apply and the exit code stays 0.
- One of git's configuration files, or a `.gitignore`, that is a named pipe makes fd wait until something writes to it. `snip find`
  passes over it, but for the file `GIT_CONFIG_GLOBAL` or `GIT_CONFIG_SYSTEM` names (ADR-0383).

## Switches for ignore files

Measured on 2026-12-24 (BL-722) with fd 10.5.2 on Windows and on Linux.

| Switch | Effect | Undone by |
|---|---|---|
| `-H`, `--hidden` | Hidden entries too | `--no-hidden` |
| `-I`, `--no-ignore` | No ignore file is read | `--ignore` |
| `-u`, `--unrestricted` | `-H -I`; a second or third `-u` changes nothing | Each half by `--no-hidden` or `--ignore` |
| `--no-ignore-vcs` | `.gitignore`, `.git/info/exclude` and git's global excludes file are not read | `--ignore-vcs` |
| `--no-global-ignore-file` | `fd/ignore` is not read | Nothing |
| `--no-ignore-parent` | Ignore files in the directories above a search path are not read | `--ignore-parent` |
| `--no-require-git` | git's ignore files apply outside a repository too, and those above a repository reach into it | `--require-git` |

- Of a switch and the one that undoes it, the last given wins. `-u` is different: `--no-hidden` and `--ignore` win over it in either
  order, so `--ignore -u` is `-H`; only a later `-H` or `-I` wins over them.
- fd's help leaves out `--no-global-ignore-file` and every switch in the last column, and so does the usage line in its errors.
- clap counts the option it suggests as given. After `-I --nope`, for which it suggests `--ignore`, the usage line no longer shows
  `--no-ignore`.
- Long names cannot be shortened: `--unres` is an unknown argument.

## Depth, pruning and exclusions

Measured on 2026-12-26 (BL-930) with fd 10.5.2 on Windows; the errors of an ignore file also on Linux.

| Option | Effect |
|---|---|
| `--min-depth <depth>` (`--mindepth`) | Only results at this depth or deeper. An entry right in a search path is at depth 1. |
| `--exact-depth <depth>` | `--min-depth` and `--max-depth` in one. Refused beside either, and beside `--prune` (exit 2). |
| `--prune` | A directory that is itself a result is not searched. Refused beside `--size` (exit 2). |
| `-E`, `--exclude <glob>` | What the glob matches is left out with all below it, whatever ignore files, `-H`, `-I` and `-u` say. |
| `--ignore-file <path>` | One more ignore file, also with `-I` and `-u`. |
| `--ignore-contain <name>` | A directory that holds an entry of this name is left out with all below it, a search path too. |

- **`-E` globs** are `.gitignore` lines behind a `!`: trailing blanks go, `!x` and `#x` are plain names, and `''` matches everything. A `[`
  that no `]` closes is an error here, though not in an ignore file. An anchored glob (one with a `/`) is matched from the first search
  path: the ignore crate takes that path's text off the front of every entry's path, so below the other search paths it rarely matches.
  A glob that does not parse stops the search (exit 1), after a pattern that does not parse.
- **`--ignore-file`** ranks below every other ignore file, git's global excludes file and `fd/ignore` included; a later one ranks above
  an earlier one. Its anchored patterns start from the working directory. One that cannot be read is reported once as
  `[fd error]: Malformed pattern in custom ignore file. <path>: <reason> (os error <number>).`; the search goes on and exits 0. A line that
  is not a valid glob is passed over without a word. A named pipe is read to its end and, without a writer, waited for.
- **`--ignore-contain`** joins the name to each directory: a path with separators or an absolute path works too.
- **Links to nothing** under `-L` are listed whatever `-E` and `--ignore-file` say. `--min-depth` applies to them.

## Ending the search early

Measured on 2026-12-27 (BL-931) with fd 10.5.2 on Windows.

| Option | Effect |
|---|---|
| `-q`, `--quiet` (`--has-results`) | Nothing is printed; exit 0 when something matched, else 1. The search ends at the first match. |
| `--max-results <count>` | The search ends after this many results. 0 is no limit. |
| `-1` | `--max-results 1`. Of `-1` and `--max-results` the last one given wins. |
| `--max-buffer-time <milliseconds>` (hidden) | How long fd holds results back to sort them. `snip find` checks it and does nothing with it. |

- **Refused together** (exit 2): `-q` with `--max-results`, even `--max-results 0` (but not with `-1`); `-x` or `-X` with any of `-q`, `-1`
  and `--max-results`. When the limiting option comes first, clap's list of what it cannot be used with names both `--exec` and
  `--exec-batch`, the given one first, and `--list-details`, given or not; `--list-details` is refused likewise.
- **`--batch-size`** alone is refused, except beside `-q`, `-1` or `--max-results`.
- **Which results** fd keeps under a limit follows its threads' walk order and changes from run to run; `snip find` keeps the first in name order.
## Where the search starts

Measured on 2026-12-27 (BL-932) with fd 10.5.2 on Windows x64 and Linux x64, not on macOS.

| Option | Effect |
|---|---|
| `-C <path>`, `--base-directory <path>` | fd makes it its working directory: search paths, `--ignore-file`, `-p` and `-a` read relative to it, and `-x`/`-X` commands start in it, so `./tool` is that folder's. The last one given wins. |
| `--search-path <path>` | A search path given as an option; repeatable. Results are as with a positional path. |
| `--relative-path` (hidden) | Undoes `-a`, and `-a` undoes it: the last one given wins. |

- **Refused together** (exit 2): `--search-path` with a positional path, or with `--strip-cwd-prefix`. An empty value of `--search-path` or
  `-C` is `a value is required for '<option>' but none was supplied`.
- **A base directory that is none** (missing, a file, a link to nothing) is `[fd error]: The '--base-directory' path "<path>" is not a
  directory.`, exit 1. It is checked after the `-x` templates and before the search paths, the patterns and the values read with them. One
  the user may not enter is `[fd error]: Could not set "<path>" as the current working directory: Permission denied (os error 13)` (Linux).
- **Its path:** on Linux the working directory is the real one, links followed. Windows keeps it as typed (letter case, junctions), without
  `..` and the dots and spaces at its end.
- **`snip find`** never changes its process's working directory, which may be a program's that used the .NET API (ADR-0502). It gives a
  command the program's full path, so a script's `$0` is that rather than `./tool`, and it refuses `-x` and `-X` where the base
  directory's path is not UTF-8, which .NET cannot start a program in.

## Long listing and hyperlinks

Measured on 2026-12-27 (BL-933) with fd 10.5.2 on Windows x64; the choice of `ls` elsewhere is read from fd's `main.rs`.

| Option | Effect |
|---|---|
| `-l`, `--list-details` | Runs `ls -l -h -d --color=always` or `--color=never` on the results, as `--exec-batch` does: paths keep `./`, `--batch-size` applies, nothing is run when nothing matched. On macOS it is `gls`, else `ls -l -h -d`, with `-G` for colour. |
| `--hyperlink[=auto\|always\|never]` (`--hyper`) | Each printed result, `--format`'s too, is wrapped in `ESC ] 8 ; ; <address> ESC \` and `ESC ] 8 ; ; ESC \`. Without a value it is `auto`: only where results are coloured. `never` by default. |

- **Refused beside `-l`** (exit 2): `-a`, `-0`, `--format`, `-x`, `-X`, `-q`, `-1` and `--max-results`. `--batch-size` alone is taken.
- **Without GNU `ls` on Windows** it is `[fd error]: 'fd --list-details' is not supported on Windows unless GNU 'ls' is installed.`, exit
  1, after the search paths, path separator and time values are checked and before the patterns are.
- **The address** is `file://`, the host's name (on Windows `/`), then the result's path joined to the working directory, a leading `.`
  taken off and `..` kept. Every byte but ASCII letters, digits and `/:-._~` is `%XX`; on Windows `\` is `/`.
- **`snip find`** takes `ls` only from a directory `PATH` gives in full (ADR-0505).

## Size

`-S`, `--size <size>` keeps the files whose length meets the constraint. Measured on 2026-12-24 (BL-903) with fd 10.5.2 on Windows
and on Linux as an ordinary user, not on macOS.

- **Value:** an optional `+` (at least) or `-` (at most), else exactly; a whole number, leading zeros allowed; and a unit, which is
  required, in either case: `b`; `k`, `m`, `g`, `t` in powers of 1000; `ki`, `mi`, `gi`, `ti` in powers of 1024. All but `b` may end in
  another `b` (`KB`, `kib`).
- Anything else, and a number or a product past 64 bits, is refused: `error: invalid value '1' for '--size <size>': '1' is not a valid
  size constraint. See 'fd --help'.`, exit 2.
- The next argument is always the value, even `-1k`, `-H`, `--` or `--help`. `-S-1k`, `-S -1k`, `-S=-1k`, `--size=-1k`, `--size -1k` and
  `-HS-1k` are the same.
- Given several times, every constraint must hold, and so must every other filter given; `-x` and `-X` get only what passed them all.
- The length counts, not the disk space: a sparse or compressed file has its full length.
- Directories, pipes, sockets, devices, links to any of them or to nothing, and entries that cannot be read are never kept, not even by
  `-S +0b`, and cause no message.
- A link to a file is judged by its own length: 0 on Windows, elsewhere that of the path it holds. With `-L` it has its target's.
- On Windows a name that ends in a dot or a space is a file to `-S` only if the name without them is one too; the length is its own.

fd checks a value given as an argument of its own only when it reaches a pattern, a path, the next option it knows or the end. An
unknown option right after it is therefore reported first: `-S 1x --nope` names `--nope`, but `-S1x --nope` names `1x`. This holds for
every option that takes a value.

## Names that are not UTF-8

Measured on Linux on 2026-12-26 (BL-744, ADR-0454) with fd 10.5.2, on names such as `bad` and the byte FF beside `bad` and U+FFFD.

- To a pipe or a file without colour, also with `-0`, `-a` and `--format`: the name's own bytes.
- At a terminal, with `--color always`, with `--path-separator` but no `--format`, and in messages: U+FFFD, one for each character cut
  short. A link, a directory or an executable has its colour; a plain file has none, not even that of `fi`.
- `-t`, `-S`, the time options and `-L` judge the file itself, never the one whose name holds U+FFFD.
- `-x` and `-X` run the program on the file's own name, whose bytes it gets (ADR-0469).
- A search path may be any bytes. Such a byte in any other argument is refused: `error: invalid UTF-8 was detected in one or more
  arguments`, the usage line, exit 2.
