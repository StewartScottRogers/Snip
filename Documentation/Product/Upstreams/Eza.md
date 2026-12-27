# eza (`snip list`)

Upstream: <https://github.com/eza-community/eza>, pinned at v0.23.5 in `UpstreamVersions.json`.

## Licence

eza is under the European Union Public Licence 1.2 (EUPL-1.2), confirmed at tag v0.23.5 on
2026-12-17 from these files, none of them source code:

- `LICENSE.txt`: "EUROPEAN UNION PUBLIC LICENCE v. 1.2", "EUPL © the European Union 2007, 2016".
- `Cargo.toml`: `license = "EUPL-1.2"`, authors "Christina Sørensen".
- `REUSE.toml` and the SPDX header of `README.md`: `SPDX-License-Identifier: EUPL-1.2`,
  "SPDX-FileCopyrightText: 2023-2024 Christina Sørensen".
- `LICENSES/` holds `EUPL-1.2.txt`, `MIT.txt` (the code kept from exa, which eza forked) and
  `CC-BY-4.0.txt` (documentation and images).

The repository root has no `NOTICE` file. GitHub's detection also names EUPL-1.2.

The pinned binary embeds the names of its dependencies, and none is a lines-of-code counter, so `--code` and
`--loc` are eza's own code and under the same rule: measured, never read (ADR-0201, 2026-12-22).

### The crates behind option suggestions and column widths

These are other projects' crates, not eza's code. The versions are those eza v0.23.5's `Cargo.lock` pins and the pinned `eza.exe` names;
eza's source was not read. Licences confirmed on 2026-12-23 (BL-643) from the licence file and `Cargo.toml` in each package, whose SHA-256
equals the lock file's checksum.

| Crate | Version | Licence | Read at | Does Snip hold any of it? |
| --- | --- | --- | --- | --- |
| `strsim` | 0.11.1 | MIT, "Copyright (c) 2015 Danny Guo", "2016 Titus Wormer", "2018 Akash Kurdekar" | <https://static.crates.io/crates/strsim/strsim-0.11.1.crate> | Not known. `JaroSimilarity` is a copy of `Snip.Fd.Options`' (BL-091), which follows the crate step for step; see `Fd.md`. |
| `unicode-width` | 0.1.14 and 0.2.2 | MIT OR Apache-2.0, "Copyright (c) 2015 The Rust Project Developers"; Snip takes MIT | <https://static.crates.io/crates/unicode-width/unicode-width-0.1.14.crate>, <https://static.crates.io/crates/unicode-width/unicode-width-0.2.2.crate> | None found: `NameWidth` is a short list of ranges, the crate a packed lookup table. Where the list came from is not known. |

The notices of both are in `THIRD-PARTY-NOTICES.txt`, with that of the Unicode data `NameWidth`'s ranges follow (`Miller.md`, "Unicode's
width data").

## How the port is made

**The port never reads eza's source** (Rust), at any tag, nor exa's. The EUPL-1.2 is a copyleft
licence: a translation of its source would be a derivative work under the EUPL, which Snip's MIT
licence cannot carry (ADR-0003). `Snip.Eza` is an independent reimplementation written only from:

- the pinned eza 0.23.5 binary's observed behaviour, which decides the right answer (ADR-0002);
- eza's documentation: `eza --help`, the man pages `man/eza.1.md`, `man/eza_colors.5.md` and
  `man/eza_colors-explanation.5.md`, and `README.md`.

No code of eza's ships in Snip, so Snip ships no eza attribution beyond naming it as the upstream
whose command line `snip list` follows (`Original/Eza/Snip.Eza.UnitLibrary/CLAUDE.md`).

`snip list --help` is Snip's own text (`SnipListHelpText`), and so are the first line of `--version`, the message for `-T` with
`-aa` and the heading above the directories that could not be read (ADR-0275). So are the messages for strict mode, for a
variable that holds no whole number (`COLUMNS`, `EZA_GRID_ROWS`, `EZA_ICON_SPACING`) and for `--code` with nothing to count, and the
advice below a refused `--time-style`; Rust's reason and clap's lines in them are exact. The help text lists the options eza's lists, by the
same names.
## Measurements

Measured on 2026-12-17 with the pinned eza 0.23.5 release (`eza.exe`, Windows x64 gnu, from the
cache `Get-UpstreamBinaries.ps1` fills; `eza --version` prints a line about eza,
`v0.23.5 [+git]` and the repository URL), output to a pipe, from Git Bash with
`MSYS_NO_PATHCONV=1`. Fixture: `a.txt` (6 bytes), `big.bin` (2000 bytes), `.hidden`,
`src/main.rs`, `src/sub/lib.rs` (empty).

### File names from standard input

With no FILE argument eza lists `.` only when standard input is a terminal. When standard input is
a pipe or a file, it reads file names from it, one per line, even without `--stdin`: `eza -1` with
an empty, redirected standard input prints nothing and exits 0; `printf 'a.txt\n' | eza -1`
prints `a.txt`. `--stdin` does the same; `EZA_STDIN_SEPARATOR=';'` splits on `;` instead of a
newline. Differential cases, whose standard input is always redirected, therefore name their
paths (`.`) on the command line.

A name keeps a CR before the newline. A name that holds NUL is reported without an error number and the others are listed, exit 2.
Input that is not UTF-8 crashes eza; `snip list` lists nothing and ends with exit code 2 (ADR-0388).

### Paths that are not UTF-8 (Linux)

Such a FILE argument, and any name below it, is listed with one U+FFFD for each character cut short: `b` + `FF` + `.txt` is `b\uFFFD.txt`. A
missing one is `"no\xFF": No such file or directory (os error 2)`, exit 2. `--absolute` and `--hyperlink` print the plain name (ADR-0423).

### Options

eza's options, grouped here by what they do (`-?`/`--help` and `-v`/`--version` exit 0):

| Group | Options |
|---|---|
| Meta | `--stdin`, `-?`/`--help`, `-v`/`--version` |
| Layout | `-1`/`--oneline`, `-l`/`--long`, `-G`/`--grid` (the default), `-x`/`--across`, `-R`/`--recurse`, `-T`/`--tree`, `-L`/`--level DEPTH`, `--code[=MODE]`, `--follow-symlinks`, `-w`/`--width COLS` |
| Display | `-F`/`--classify [WHEN]`, `-X`/`--dereference`, `--absolute [on\|off\|follow]`, `--color [WHEN]`, `--color-scale [all\|age\|size...]`, `--color-scale-mode fixed\|gradient`, `--icons [WHEN]`, `--hyperlink [WHEN]`, `--no-quotes`, `--short-nix` (WHEN is `always`, `auto` or `never`) |
| Filtering | `-a`/`--all` (twice adds `.` and `..`), `-A`/`--almost-all`, `-d`/`--treat-dirs-as-files`, `-D`/`--only-dirs`, `-f`/`--only-files`, `--show-symlinks`, `--no-symlinks`, `-I`/`--ignore-glob GLOBS` (pipe-separated), `--git-ignore` |
| Sorting | `--group-directories-first`, `--group-directories-last`, `-s`/`--sort FIELD`, `-r`/`--reverse` |
| Long view | `-h`/`--header`, `-i`/`--inode`, `--loc[=MODE]`, `-o`/`--octal-permissions`, `-H`/`--links`, `-b`/`--binary`, `-B`/`--bytes`, `--total-size`, `-S`/`--blocksize`, `-g`/`--group`, `--smart-group`, `-n`/`--numeric`, `-t`/`--time FIELD`, `-m`/`--modified`, `-u`/`--accessed`, `--changed`, `-U`/`--created`, `--time-style STYLE`, `-O`/`--flags`, `-Z`/`--context`, `--git`, `--git-repos`, `--git-repos-no-status`, `-M`/`--mounts`, `-@`/`--extended`, `--no-permissions`, `--no-filesize`, `--no-user`, `--no-time`, `--no-git` |

The values `--sort` accepts, from its error message: `name, Name, .name, .Name, size, ext, Ext,
date, age, changed, accessed, created, type, none`.
On Linux it also accepts `inode`, listed between `created` and `type`.
`--time` accepts `modified, changed, accessed, created` (and `mod`, `acc`, `ch`, `cr`);
`--time-style` accepts `default, iso, long-iso, full-iso, relative, +<CUSTOM_FORMAT>`.

An option whose value is optional (`-F`, `--absolute`, `--color`, `--icons`, `--hyperlink`) takes
the next argument as its value: `eza -1F .` fails with `invalid value '.' for '--classify
[<WHEN>]'`.

| Command line (in the fixture) | Output | Exit |
|---|---|---|
| `-1 .` | `a.txt`, `big.bin`, `src` (hidden files left out) | 0 |
| `.` (no width, output a pipe) | one name per line, as `-1` | 0 |
| `-1a .` / `-1A .` | `.hidden` first, then as `-1` | 0 |
| `-1aa .` | `.`, `..`, then as `-1a` | 0 |
| `-1 --sort=size .` | `src`, `a.txt`, `big.bin` | 0 |
| `-1 -r .` | `src`, `big.bin`, `a.txt` | 0 |
| `-1 -s ext .` | `src`, `big.bin`, `a.txt` | 0 |
| `-1 --group-directories-first .` | `src`, `a.txt`, `big.bin` | 0 |
| `-1D .` / `-1f .` | `src` / `a.txt`, `big.bin` | 0 |
| `-1 -I '*.txt\|*.bin' .` | `src` | 0 |
| `-1 -d src` | `src` | 0 |
| `-w 20 .` | `a.txt    src`, `big.bin` (grid, down then across) | 0 |
| `-x -w 20 .` | `a.txt  big.bin`, `src` (across) | 0 |
| `-T .` | `.`, then `├── a.txt`, `├── big.bin`, `└── src`, `    ├── main.rs`, `    └── sub`, `        └── lib.rs` | 0 |
| `-T -L 1 .` | the tree to depth 1 | 0 |
| `-1R .` | `.`'s entries, a blank line, `.\src:` and its entries, then `.\src\sub:` (the separator is the platform's) | 0 |
| `-1 a.txt src` | `a.txt`, a blank line, `src:`, `main.rs`, `sub` | 0 |
| `-lhB --time-style=long-iso a.txt` | `Mode  Size Date Modified    Name`, `-a---    6 2026-12-17 04:50 a.txt` | 0 |
| `-l --no-time --no-permissions a.txt big.bin` | `   6 a.txt`, `2.0k big.bin` | 0 |
| `-lb big.bin` | `-a--- 2.0Ki 17 Dec 04:50 big.bin` | 0 |
| `-l -O a.txt` | `-a--- 6 archive 17 Dec 04:50 a.txt` | 0 |
| `-lgHi src` | no group, link or inode column on Windows | 0 |
| `-1 --color=always a.txt src` | `a.txt` uncoloured, `main.rs` as `ESC[1;33m`, `sub` as `ESC[1;34m` | 0 |
| `-1 --icons=always a.txt` | an icon (U+F15C), a space, `a.txt` | 0 |
| `--code .` | a table of languages, files, lines, code, comments, blanks and a bar | 0 |

On Windows the long view's permission column is the file attributes (`-a---`, `d----`), and the
`-g`, `-H`, `-i` columns are empty; on Linux and macOS they are Unix permissions, group, links and
inode. Platform-dependent output is pinned per platform.

### Exit codes

| Exit | When (measured) |
|---|---|
| 0 | Success, including an empty listing. |
| 2 | A command-line error from the argument parser: an unknown option (`error: unexpected argument '--bogus' found`, a `tip:` naming a similar option, the usage line, `For more information, try '--help'.`), an invalid value (`--sort`, `--color`, `--time`, `--time-style`, `--absolute`, `-F` with a non-WHEN value), a non-number for `-L` or `-w` (`invalid digit found in string`), a missing value (`-L`). |
| 2 | A FILE that does not exist: `"nosuch": The system cannot find the file specified. (os error 2)` on standard error (the OS's message and error number); the other FILEs are still listed. |
| 3 | Strict mode (`EZA_STRICT` set) rejecting options that do not combine, such as `-1` with `-l`; `-T` with `-aa`; or a `COLUMNS`, `EZA_GRID_ROWS` or `EZA_ICON_SPACING` it reads that is not a whole number. The messages are Snip's own (ADR-0275). |

The man page lists 0 (success), 1 (an I/O error), 3 (a command-line problem) and 13 (permission
denied); the binary's answers above (2 for a parser error and for a missing FILE) win (ADR-0002).
Measured quirk: with `EZA_STRICT=1`, `eza -1 -s name -s size a.txt` exits 3: strict mode refuses
every command line without `--long`, but for `--code`.

### Control characters in names

eza writes C0 controls and DEL in names, link targets and headings as text (`\u{1b}`, `\t`), at a terminal or not (ADR-0334). C1 controls (U+0080 to
U+009F) there, and every control character in the name of an extended attribute (`-l@`), go out as they are.

Snip differs at a terminal (ADR-0415). Where standard output is one, C1 controls in names, `--absolute` paths, link targets, a FILE's parent,
directory headings and `--git-repos` branch names are written as eza writes C0 controls (`\u{9b}`), painted `cc` where eza paints those and
counted in the width; C0 controls, DEL and C1 controls in an extended attribute's name and in a mount's source and type (`-M`) are written so
too, in the paint around them. Where standard error is one, the same is done to the path of a directory that cannot be read and to what a
usage error quotes; its own line feeds stay. A FILE that cannot be read is quoted with escapes on every standard error, as eza quotes it.
The address of `--hyperlink` is percent-encoded anyway, and format and bidirectional characters stay. A pipe and a file always get eza's
bytes, also with `--color=always`. A Git Bash window without ConPTY is taken for a pipe.

### Environment variables

From the man page, checked against the binary where noted. Each `EZA_` variable falls back to its
`EXA_` counterpart when unset.

| Variable | Effect |
|---|---|
| `COLUMNS` | The terminal width for the grid; `-w` wins. With `COLUMNS=10`, `eza .` prints one name per line. |
| `EZA_STRICT` | Strict mode: conflicting options exit 3 (measured above). |
| `EZA_GRID_ROWS` | The minimum number of rows before `--grid --long` uses the grid-details view. |
| `EZA_ICON_SPACING` | Spaces between an icon and its name. |
| `NO_COLOR` | Turns colours off whatever its value; `--color` wins. |
| `LS_COLORS`, `EZA_COLORS` | Colour scheme (format in `eza_colors(5)`); measured: `EZA_COLORS='*.txt=31'` prints `ESC[31ma.txt`. |
| `EZA_OVERRIDE_GIT` | Set to anything, empty included, removes the `--git` and `--git-repos` columns, as `--no-git` does; `--git-ignore` still works. |
| `EZA_MIN_LUMINANCE` | Minimum luminance (-100 to 100) for `--color-scale`. |
| `EZA_ICONS_AUTO` | As `--icons=auto` unless `--icons` is given. |
| `EZA_STDIN_SEPARATOR` | Separator for file names read from standard input (measured above). |
| `EZA_CONFIG_DIR` | Where the configuration and theme files are read (default `$XDG_CONFIG_HOME/eza` or `$HOME/.config/eza`). |

### git's configuration and global excludes file

Measured on Linux and Windows (2026-12-26, BL-908), each place naming its own excludes file, for `--git-ignore`, `--git` and
`--code`; `--git-repos` uses the files of `--git`. Snip reads the same places (ADR-0466). "Home" is `HOME` on Linux; on Windows
it is the first of `HOME`, `HOMEDRIVE`+`HOMEPATH` and `USERPROFILE` that has the file.

| File, the last to set something winning | Linux | Windows |
|---|---|---|
| system | `/etc/gitconfig` | `Git\config` in `PROGRAMDATA`, then over it `etc\gitconfig`, or else `mingw64\etc\gitconfig`, of the Git whose `git.exe` or `git.cmd` is on `PATH` |
| `git/config` | in `XDG_CONFIG_HOME` when it is set (empty: nowhere), else in `.config` of the home | the first of: in `XDG_CONFIG_HOME`, `APPDATA`, `LOCALAPPDATA`, `.config` of each home |
| user | `.gitconfig` of the home | the same |
| repository | `.git/config` | the same |

`core.excludesFile` is read as git reads it (quotes, comments, `include`, a leading `~/`, relative to the working tree).
Any setting counts, an empty one or one that names nothing too; only without one is `git/ignore` read, beside `git/config`
above (on Windows the first that exists).

| Variable | `--git-ignore`, `--git` | `--code` |
|---|---|---|
| `GIT_CONFIG_GLOBAL` | when not empty, replaces the user's `.gitconfig`, not `git/config` | not read |
| `GIT_CONFIG_SYSTEM` | replaces `/etc/gitconfig` (Windows: the Git's `etc\gitconfig`); empty means no such file on Linux, not set on Windows | not read |
| `GIT_CONFIG_NOSYSTEM` | `true`, `yes`, `on` or a number but 0 drops that file; `PROGRAMDATA`'s stays | not read |
| `GIT_CONFIG`, `GIT_CONFIG_COUNT`, `GIT_CONFIG_PARAMETERS` | not read | not read |

- A configuration file that is a directory, `/dev/null`, a link to `/dev/zero` or unreadable counts as absent, and the
  `--git` column stays. eza waits for ever at a named pipe.
- A malformed one means git opens no repository: no column, and nothing is ignored, not even by `.gitignore`, `--code` included.
- Not measured: macOS.

## Port plan

The part libraries already in `Original/Eza/`, plus an options library, one task each:

| Library | Owns |
|---|---|
| `Snip.Eza.Options` (new) | The command line: every option above, eza's parser errors (exit 2) and strict mode (exit 3), the environment variables. |
| `Snip.Eza.Metadata` | Each entry's metadata: kind, size (decimal, binary, bytes), timestamps and time styles, permissions or attributes, links, inode, owners, flags. |
| `Snip.Eza.Sorting` | Filtering (`-a`, `-A`, `-D`, `-f`, `-I`, `--git-ignore`, symlink filters) and sort orders (`-s`, `-r`, directory grouping). |
| `Snip.Eza.Tree` | `--recurse` and `--tree` traversal with `--level`, and the tree's branch glyphs. |
| `Snip.Eza.Render` | The one-line, grid, across and long layouts, the header, colours (`LS_COLORS`, `EZA_COLORS`, `NO_COLOR`), icons, classify, quoting, hyperlinks. |
| `Snip.Eza.Git` | The `--git` and `--git-repos` columns, read by hand from `.git` (no library). |

`Snip.Eza.UnitLibrary` wires them and answers eza's exit codes. `Snip.Eza.Code`, added after them, counts
lines of code for `--code` and `--loc` (ADR-0201).
