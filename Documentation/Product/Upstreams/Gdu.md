# gdu (`snip disk`)

Upstream: <https://github.com/dundee/gdu>, pinned at v6.0.0 in `UpstreamVersions.json`.

## Licence

gdu is under the MIT licence, confirmed at tag v6.0.0 on 2026-12-17 from:

- `LICENSE.md`: "Copyright 2020-2021 Daniel Milde <daniel@milde.cz>", followed by the standard
  MIT permission and warranty text.

The repository root has no `NOTICE` file at that tag. GitHub's detection also names MIT.

Snip takes gdu under the MIT licence, the same licence as Snip's own code. The attribution this
requires is in `Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md`.

### badger, the database behind `--db x.badger`

`github.com/dgraph-io/badger/v4` v4.9.6, the version in gdu's `go.mod`, is under the Apache License 2.0, confirmed on 2026-12-27
(BL-580) from `LICENSE` at tag v4.9.6, before its source was read; the repository has no `NOTICE` file there. Snip's reader and
writer in `Snip.Gdu.Storage` follow its formats (ADR-0565), and its notice is in `THIRD-PARTY-NOTICES.txt`. Snappy's block format
is read from its description; no Snappy, FlatBuffers or protobuf source was used.

### The modules behind the command line and the config file

Versions from `go.mod` at tag v6.0.0, the same as the pinned `gdu.exe` names. Licences confirmed on 2026-12-23 (BL-643) from the licence
files in the module files the Go proxy serves. The notices of both are in `THIRD-PARTY-NOTICES.txt`.

| Module | Version | Licence and copyright line | Read at | Does Snip hold any of it? |
| --- | --- | --- | --- | --- |
| `github.com/spf13/pflag` | v1.0.10 | BSD-3-Clause, "Copyright (c) 2012 Alex Ogier", "Copyright (c) 2012 The Go Authors" | <https://proxy.golang.org/github.com/spf13/pflag/@v/v1.0.10.zip> | Yes, by comparison: `GduFlagParser` takes the steps of `parseLongArg` and `parseSingleShortArg` and holds pflag's error texts. |
| `gopkg.in/yaml.v3` | v3.0.1 | MIT for the files from libyaml, "Copyright (c) 2006-2011 Kirill Simonov"; Apache-2.0 for the rest, "Copyright (c) 2011-2019 Canonical Ltd", with a `NOTICE` | <https://proxy.golang.org/gopkg.in/yaml.v3/@v/v3.0.1.zip> | Yes, by comparison: `GduYamlFloat` quotes `resolve.go`'s number pattern, `GduYamlTimestamp` its date layouts, and the errors are its texts. `GduYamlScalarText` applies the quoting rules of `encode.go` and `emitterc.go`. The reader itself is hand-built (ADR-0123). |

`snip disk`'s screen measures characters with `TerminalCellWidth` in `Shared/TerminalDevices`, whose ranges follow Unicode's data:
`Miller.md`, "Unicode's width data", records its licence.

## How the port is made

**The port may read gdu's source** (Go) and translate it to C#. ADR-0003 asks for the licence to be
confirmed first, and it is, above; the MIT licence allows a derived work that keeps its copyright
and permission notice. The gdu 6.0.0 binary, not the source, decides what the correct output and
exit codes are (ADR-0002). The man page (`gdu.1.md`) and `configuration.md` at the tag describe the
options and the config file.

gdu is an interactive terminal program, but when standard output is not a terminal it runs
non-interactively by itself (measured: every run below, output to a pipe, printed a listing and
exited without `-n`). The first port covers that non-interactive mode: the listing, `--summarize`,
`--top`, `--depth`, the filters and the JSON export and import. The terminal UI (browsing, sorting,
columns, ignoring, help, scan progress) followed in ADR-0196, deleting and emptying in ADR-0204, scanning again (`r`) in ADR-0315, marking items to delete them or print their paths in ADR-0316, the shell,
opening an item and Ctrl+Z in ADR-0312, the name and type filters (`/`, `T`) in ADR-0318, viewing files (`v`) in ADR-0313, the config file's `style:` and `sorting:` in ADR-0320, and the disk screen of `--show-disks` in ADR-0356 (the table is ADR-0235); the mouse (`--mouse`) in ADR-0559, the other keys and the scan preview in BL-549, and BadgerDB storage (`--db x.badger`) in ADR-0565. The
web UI (`--web`) and `--self-update` are refused by design (ADR-0188).

## Measurements

Measured on 2026-12-17 with the pinned gdu 6.0.0 release (`gdu.exe`, Windows x64, from the cache
`Get-UpstreamBinaries.ps1` fills), output to a pipe, from Git Bash. `gdu --version` prints three
tab-separated lines: `Version:\t v6.0.0`, `Built time:\t <date>`, `Built user:\t runner`, exit 0.

Fixture `t`: `a/one.txt` (1000 bytes), `a/b/two.json` (5000 bytes), `c/x.yaml` (1 byte),
`.h/h.txt` (300 bytes). Fixture `u`: files of 1023, 1024, 1536 and 1048576 bytes.

### Listing (non-interactive)

The listing of a directory shows its direct children, largest first: a size right-aligned in a
column, a space, then the name. A directory's name is prefixed with `/`; a file's is not. On
Windows the disk usage equals the apparent size for these files, so `-a` changed nothing here (see
[the size on disk on Windows](#size-on-disk-on-windows)); on
Linux and macOS disk usage counts allocated blocks and differs.

| Command line | Output (one line each) | Exit |
|---|---|---|
| `gdu t`, `-n t`, `-np t`, `-npa t`, `-npu t`, `-npc t`, `-npB t` | `    5.9 KiB /a`, `      300 B /.h`, `        1 B /c` | 0 |
| `-npa --no-prefix t` | `       6000 /a`, `        300 /.h`, `          1 /c` | 0 |
| `-npsa t` | `  6.2 KiB t` (the total and the path as given) | 0 |
| `-npa -t 2 t` | `  4.9 KiB <absolute>\t\a\b\two.json`, `   1000 B <absolute>\t\a\one.txt` (largest files, absolute paths) | 0 |
| `-npa --top 0 t` | as without `--top` | 0 |
| `-npaC t` | `    5.9 KiB           3 /a`, `      300 B           1 /.h`, `        1 B           1 /c` (item count column) | 0 |
| `-npa -H t` | `/.h` left out (hidden directory) | 0 |
| `-npa --si t` | `     6.0 kB /a`, `      300 B /.h`, `        1 B /c` | 0 |
| `-npak t` | `    5.9 KiB /a`, `    0.3 KiB /.h`, `    0.0 KiB /c` | 0 |
| `-npa --reverse-sort t` | smallest first: `/c`, `/.h`, `/a` | 0 |
| `-np t` with `sorting: {by: name}` in the config file (also `size`, `mtime`, `itemCount`) | that order, descending unless `order: asc`; a tie by name in the same direction. Another `by` is `size`, another `order` descending, both read in exact letter case. `--reverse-sort` turns it round; `--depth` sorts each level by it, `--top` ignores it | 0 |
| `-npa --depth 2 t` | every item to depth 2 with absolute paths, a directory before its children, each level largest first, the root first (`  6.2 KiB <absolute>\t`) | 0 |
| `-npa -T json t` | `    4.9 KiB /a`, `      512 B /c`, `      512 B /.h` (only `.json` files counted; directories without a match keep a 512 B entry size) | 0 |
| `-npa -E txt t` | `    4.9 KiB /a`, `      512 B /.h`, `        1 B /c` | 0 |
| `-npa --min-size 500 t` | `    5.9 KiB /a` | 0 |
| `-np t/a/one.txt` | `   1000 B one.txt` | 0 |
| `-np t/a t/c` | each root on its own line with its absolute path, largest first | 0 |
| `-np -i <abs t/a> t` | `/a` left out | 0 |
| `-npM t/c`, `-np --since 2020-01-01 t/c` | `        1 B x.yaml` | 0 |
| `-npa --collapse-path t`, `-npa --show-symlink-target u` | as without | 0 |
| `-npa --show-symlink-target v/sub` (Linux; `up` links to `../real.txt`) | `@      11 B up -> ../real.txt`: each listed link's own text, also with `-L`; a root link, `--top` and `--depth` show none; on a terminal the name is bold cyan (ADR-0156) | 0 |
| `-npa --show-symlink-target w` (Windows; `junc` is a directory junction or mounted volume) | `        0 B junc`: a file of no bytes, never gone through, with or without `-L`; given as the root it is followed (ADR-0219) | 0 |
| `-npa v/rel`, `-npa dl` (`rel` links to a file of 100 bytes, `dl` to a directory) | `    100 B rel`; the directory's entries: a root link is followed (ADR-0214) | 0 |
| `-npa broken` | Linux: `Error: stat <absolute>/broken: no such file or directory`; Windows: `Error: CreateFile <absolute>\broken: The system cannot find the file specified.` | 1 |
| `-np z` (Linux; `z` holds `good` and a file named `bad` and the byte FF) | both listed and counted, no error; the byte is written as it is, and to a log as `\xff` in quotes (ADR-0297, ADR-0454) | 0 |
| `-np p` (Linux; `p/closed` may not be read) | listed with the flag `!`; stderr `gdu: cannot read directory '<absolute>/p/closed': Permission denied` | 0 |
| `-npa t` (`t/no` may not be read, `t/many` holds three such directories) | `.   1.5 KiB /many`, `!     512 B /no`: each directory that cannot be read counts 512 bytes of apparent size, as an empty one does, in every total above it, and in `-o` and `--db`; its disk usage is its own. Under a file filter (`-T`, `--min-size`), `/many` is 2.0 KiB, as if it held empty ones. Windows: `Access is denied.` on stderr | 0 |
| `-npa f t` (`f` is a file) | `!     512 B <absolute>/f`; without `-a` the blocks `f` takes, on Windows 0 B; stderr `gdu: cannot read directory '<absolute>/f': Not a directory` (Windows: `The system cannot find the path specified.`) | 0 |
| `-np p` (Linux; `p` is a named pipe, socket or device, or a link to one) | nothing: a directory that cannot be read (`-npas p`: `    512 B p`); stderr `gdu: cannot read directory '<absolute>/p': Not a directory`; with `-o` it is refused as a file is. It is never opened, so a pipe without a writer holds nothing up | 0, with `-o` 1 |
| `-npaL v` (`broken` links to nothing) | `broken` is left out; stderr `gdu: cannot access '<absolute>/v/broken': No such file or directory` (Windows: `The system cannot find the file specified.`), and the directory's flag is `!` | 0 |
| `-np -m 99 t` | as without (`--max-cores` is capped at 32) | 0 |

Units (fixture `u`): binary prefixes by default, one decimal, bytes below 1024:
`    1.0 MiB f1048576`, `    1.5 KiB f1536`, `    1.0 KiB f1024`, `     1023 B f1023`.
With `--si`: `1.0 MB`, `1.5 kB`, `1.0 kB`, `1.0 kB` (1023 bytes is already `1.0 kB`).

### Size on disk on Windows

Measured on 2026-12-24 on NTFS. The export of files of 4,000,000 bytes, each given its attribute, and of one of 5 GiB without data:

| File | gdu's export |
|---|---|
| plain, or with the offline attribute | `"asize":4000000,"dsize":4000000` |
| compressed (`compact /c`) | `"asize":4000000,"dsize":253952`: the bytes it occupies |
| sparse, half of it empty | `"asize":4000000,"dsize":1966080` |
| sparse, 5 GiB without data | `"asize":5368709120`, no `dsize`: 0 bytes |
| online-only (the recall-on-open attribute) | `"asize":4000000`, no `dsize`: 0 bytes |
| a link to the compressed file | with `-L` or as the root its `dsize`, otherwise none |

The recall-on-data-access attribute counts 0 bytes too (`dir_windows.go`; not measured, as Windows does not let a program set it). A
compressed or sparse file whose size on disk cannot be read counts its apparent size. A file with several hard links counts each time.

### Database storage

Measured on 2026-12-22 (Windows): `-np --db x.sqlite t` prints the listing of `t` and stores it; `-np --db x.sqlite -r t` prints the
same listing from the database, also with `-s`, `-t`, `--depth`, `-C`, `--reverse-sort` and `-o`, whatever has changed on the disk
and whether or not `t` still exists. The file and the directories that lead to it are created. A run that scans replaces
the database; `-f` and `-r` do not. Given a file instead of a directory, gdu lists it and leaves the database empty.

The SQLite file holds `items` (one row per file and directory with its totals, children found through an index on
`parent_id, name`) and `metadata`: `top_dir_path`, and `analysis`, the JSON
`{"format":1,"root":"<absolute path>","state":"complete"}`. The state is `unfinished` while the scan runs and `stopped` when
its user stopped it. The errors are in the table below.

In the terminal UI (ADR-0328) deleting, emptying and `r` change the database too, and a database that cannot be loaded is an error before the
UI starts. In a listing from `-r`, snip deletes only what is still as it was stored, until `r`; gdu deletes whatever has the name.

### JSON export and import

`-o FILE` writes the analysis as JSON (`-o -` to standard output) and prints nothing else; `-f FILE`
reads it back and prints the listing as if it were scanned. Measured `-np -o - t/c`:

```
[1,2,{"progname":"gdu","progver":"v6.0.0","timestamp":<unix seconds>},
[{"name":"<absolute t\\c>","gdu_asize":1,"gdu_dsize":1,"items":2,"mtime":<unix seconds>},
{"name":"x.yaml","asize":1,"dsize":1,"mtime":<unix seconds>}]]
```

`--output-attrs name,asize` keeps only those attributes (`gdu_asize` on the root, `asize` on the
rest). The attributes are `name,asize,dsize,shsize,items,mtime,notreg,ino,dev`. On Linux and macOS a directory on another
device than the one above it has `"dev":<number>` after `mtime`, 0 for a browsed archive or one that cannot be described; the top directory
never has it, nor does any in an export through `--db` (measured on Linux). `-np -f out.json`
printed `        1 B x.yaml`, exit 0.

What is at `-o`'s path decides how it is written (measured on Linux and Windows on 2026-12-24; ADR-0366). `N` is a random number, and a failure
once there is an export is printed twice, the second time without `Error: scanning dir: ` (with `-r`, `Error: reading stored analysis: `):

| At the path | gdu 6.0.0 | Exit |
| --- | --- | --- |
| nothing, or a link that leads nowhere | a new file, mode 0600 | 0 |
| a file, or a link to one | a new file with its permissions in its place; other hard links keep the old one | 0 |
| a file no other can be made beside | emptied and written in place | 0 |
| a pipe, a device (`/dev/stdout`, `NUL`, `CON`) | written to | 0 |
| a socket | `opening output file: open sock: no such device or address`, twice | 1 |
| a directory | `opening output file: open d: is a directory`, twice | 1 |
| a file that is read-only, or on Windows held open without sharing | `Error: opening output file: open x.json: permission denied`, before the scan | 1 |
| nothing, in a directory that is missing | `Error: opening output file: open no/.x.json.N.tmp: no such file or directory`, before the scan | 1 |
| nothing, and the name is only spaces, on Windows | `Error: scanning dir: writing output file: rename .\. .N.tmp  : The system cannot find the path specified.`, once | 1 |
| a file, and the disk is full | `write ./.x.json.N.tmp: no space left on device`, twice; the file stays, unless it was written in place | 1 |
| a file that may not be replaced (another user's in a sticky directory, or on Windows held open) | `Error: scanning dir: writing output file: rename ./.x.json.N.tmp x.json: operation not permitted`, once | 1 |

`-f` reads at most 10,000 arrays and objects open inside each other, so 9,997 directories inside each other below the top one; the next is an
error, whatever follows it (measured on 2026-12-23). A total too large for an int64 wraps around without an error.

The options that shorten a listing cut the export (measured on 2026-12-23, `-np -o -`; ADR-0249):

| Command line | What is written |
|---|---|
| `-s t` | The root line alone, with the totals of the whole tree: `items` 9 |
| `-t 2 t` | The two files of the largest apparent size under `t`, `a` and `b`, a directory placed where its first file is; totals count only what is written: `t` has 6000 bytes and `items` 5 |
| `-t 3` of a directory with no file below it | The root line alone, 512 bytes, `items` 1 |
| `--depth 1 t` | `t` and its entries, each level largest disk usage first, with the totals of the whole tree; a directory whose entries are cut ends as an empty one does |
| `-s -t 1 --depth 1 t` | As `-s`; `-t` in turn wins over `--depth` (in a listing `-t` wins over `--depth`, and that over `-s`) |
| `-t -1 t`, `--depth -1 t` | The whole tree |

`-a` and `--reverse-sort` change none of them. A cut export never has a directory's own `dsize`
(`export.go`; not measured, as Windows gives a directory none).

### Options

Every flag in `gdu --help` (cobra/pflag syntax: `--flag value`, `--flag=value`, bundled short
flags `-npa`, list flags split on commas):

| Option | Value | Non-interactive effect |
|---|---|---|
| `--archive-browsing` | | Zip, jar and tar archives (plain, gzip, bzip2, xz) read as directories, by the scans that build a whole tree: with `--depth`, `--top`, `--output-file`, `--db` or `--sequential`. A plain listing shows no contents (ADR-0215). An xz file asking for a dictionary over 64 MiB stays a file (ADR-0343). In the terminal UI archives open like directories, and no key changes, views, opens or starts anything in one (ADR-0346) |
| `--collapse-path` | | Collapse single-child directory chains (interactive; no change measured) |
| `--config-file` | path | Config file (default `$HOME/.gdu.yaml`) |
| `--ctrl-c-quits` | | Interactive only |
| `-D`, `--db` | path | Also store the scan: a name ending in `.badger` is a BadgerDB directory (ADR-0565), any other an SQLite file (ADR-0205) |
| `--depth` | int | Listing to that depth (0 ignores it) |
| `--enable-profiling` | | pprof on localhost:6060 (refused by design, exit 2: snip never touches the network, ADR-0188) |
| `-E`, `--exclude-type` | list | Exclude files by extension |
| `--exclusive-size` | | Disk usage counts only the bytes shared with no other file, `shsize` in an export the rest: Linux (FIEMAP) and macOS only, ignored on Windows (ADR-0264) |
| `-L`, `--follow-symlinks` | | Size of the file a symlink points to |
| `-h`, `--help` | | Help text, exit 0 |
| `-i`, `--ignore-dirs` | list | Paths to ignore (default `/proc,/dev,/sys,/run`) |
| `-I`, `--ignore-dirs-pattern` | list | Path regular expressions to ignore |
| `-X`, `--ignore-from` | path | Patterns to ignore, from a file |
| `-G`, `--ignore-from-gitignore` | path | `.gitignore`-style patterns, from a file |
| `-f`, `--input-file` | path | Import analysis from JSON |
| `--interactive` | | Force the terminal UI |
| `-l`, `--log-file` | path | Log file (default `/dev/null`; `-` is standard output), emptied first |
| `--max-age`, `--min-age` | duration | mtime filters (`7d`, `2h30m`, `1y2mo`, `1w`) |
| `-m`, `--max-cores` | int | Cores to use, at most 32 |
| `--min-size` | int | Ignore smaller files and directories without matches |
| `--mouse` | | Interactive only |
| `-c`, `--no-color` | | No colour |
| `--no-confirm-quit`, `--no-delete`, `--no-spawn-shell`, `--no-view-file` | | Interactive only |
| `-x`, `--no-cross` | | Do not cross file system boundaries |
| `-H`, `--no-hidden` | | Ignore hidden directories |
| `--no-prefix` | | Raw byte counts |
| `-p`, `--no-progress` | | No progress line, which gdu shows on standard output at a terminal alone (ADR-0414) |
| `-u`, `--no-unicode` | | No Unicode bar symbols |
| `-n`, `--non-interactive` | | Non-interactive |
| `--output-attrs` | list | JSON attributes to export |
| `-o`, `--output-file` | path | Export JSON |
| `-r`, `--read-from-storage` | | List the scan stored in `--db` instead of scanning |
| `--reverse-sort` | | Turn the order round: smallest first, unless the config file sorts otherwise |
| `--self-update` | | Update from GitHub (refused by design, exit 2: snip never touches the network, ADR-0188) |
| `--sequential` | | Sequential scan |
| `--shell` | string | Interactive only |
| `-A`, `--show-annexed-size` | | With `-L`, a broken link to a git-annex file counts the size in its key; nothing without `-L` (measured, ADR-0264) |
| `-a`, `--show-apparent-size` | | Apparent size |
| `-d`, `--show-disks` | | Mounted disks as a table: Device, Size, Used, Free, Used%, Mount point (ADR-0235), or at a terminal without `-n` a screen to choose one to scan (ADR-0356); on Windows prints `Error: loading mount points: Only Linux platform is supported for listing devices` |
| `-k`, `--show-in-kib` | | Sizes in KiB (or kB with `--si`) |
| `-C`, `--show-item-count` | | Item count column |
| `-M`, `--show-mtime` | | Latest mtime (no change measured in the listing) |
| `-B`, `--show-relative-size` | | Relative size (no change measured in the listing) |
| `--show-symlink-target` | | A listed symbolic link as `name -> target` |
| `--si` | | Decimal SI prefixes |
| `--since`, `--until` | RFC3339 or `YYYY-MM-DD` | mtime filters |
| `-s`, `--summarize` | | Total only |
| `-t`, `--top` | int | Top N largest files |
| `--trash-command` | string | Interactive only |
| `-T`, `--type` | list | Include files by extension |
| `-v`, `--version` | | Version, exit 0 |
| `--web`, `--web-listen`, `--web-open` | | Web UI (refused by design, exit 2: snip never touches the network, ADR-0188) |
| `--write-config` | | Write the configuration to the config file (the last `--config-file` given, else the default one), then run |

Subcommands: `gdu help` (the help text, exit 0) and `gdu completion bash|zsh|fish|powershell`
(cobra's completion scripts, exit 0).

### Errors and exit codes

gdu exits 0 on success and 1 on every error, which it prints on stderr as one line starting
`Error: ` (no usage text follows):

| Command line | stderr | Exit |
|---|---|---|
| `-np nosuch` | `Error: GetFileAttributesEx <absolute>\nosuch: The system cannot find the file specified.` (OS error text; Linux and macOS differ) | 1 |
| `--bogus` | `Error: unknown flag: --bogus` | 1 |
| `-t x t` | `Error: invalid argument "x" for "-t, --top" flag: strconv.ParseInt: parsing "x": invalid syntax` | 1 |
| `-np t t/c` | `Error: directory <absolute t\c> is nested in <absolute t>, scanning both would count it twice` | 1 |
| `-np --max-age bad t` | `Error: invalid time filter: invalid --max-age value: invalid duration format "bad". Use combinations like 7d, 2h30m, 1y2mo` | 1 |
| `-np --since bad t` | `Error: invalid time filter: invalid --since value: invalid time value "bad". Use RFC3339 timestamp or YYYY-MM-DD` | 1 |
| `-np -f nosuch.json` | `Error: opening input file: open nosuch.json: <OS error text>` | 1 |
| `-np -f deep.json`, with 9,998 directories inside each other below the top one | `Error: reading analysis: exceeded max depth` | 1 |
| `-np -X nosuch t` | `Error: open nosuch: <OS error text>` | 1 |
| `-np --interactive t` | `Error: --interactive and --non-interactive cannot be used at once` | 1 |
| `-np -r t` | `Error: --read-from-storage requires --db` | 1 |
| `-np --db x.sqlite --sequential t` | `Error: --sequential and --db cannot be used at once` | 1 |
| `-np --db x.sqlite t/a t/c` | `Error: --db accepts only one directory to scan` | 1 |
| `-np --db none.sqlite -r t` | `Error: reading the database: GetFileAttributesEx none.sqlite: The system cannot find the file specified.` (OS error text) | 1 |
| `-np --db x.sqlite -r t/a`, the database holding `t` | `Error: reading stored analysis: the database holds no analysis of <absolute t\a>, it holds the analysis of <absolute t>` | 1 |
| the same, the database empty | `Error: reading stored analysis: the database holds no analysis of <absolute t\a>` | 1 |
| `-np --db x.sqlite -r t`, state `unfinished` | `Error: reading stored analysis: <absolute t>: the stored analysis is incomplete, scan again` | 1 |
| the same, another `format` or state, or no `analysis` record | `Error: reading stored analysis: the database was written by another version of gdu, scan again to replace it` | 1 |
| `-np --db t/c/x.yaml t` | `Error: refusing to use t/c/x.yaml as the database: it is not an SQLite database` | 1 |
| `-np --db t t` | `Error: refusing to use t as the database: it is not a regular file` | 1 |
| `-np --db p t` (Linux; `p` is a named pipe, a socket, or a link to one, to a device, to a file or to nothing) | `Error: refusing to use p as the database: it is not a regular file`; `p` stays as it is (ADR-0366). So with `-n`, `-f` and the terminal UI, and with `-r`, but for a link to nothing: `Error: reading the database: stat p: no such file or directory` | 1 |
| `-np --db NUL t`, also with `-r` (Windows) | `Error: refusing to use NUL as the database: it is not a regular file` | 1 |
| `-np --db ' ' t`, also with `-f` (Windows; one or more spaces, measured on 2026-12-24) | `Error: creating sqlite analyzer: unable to open database file (14)` | 1 |
| the same with `-r` | `Error: reading the database: GetFileAttributesEx  : The system cannot find the path specified.` | 1 |
| `-np -f ' '` (Windows) | `Error: opening input file: open  : The system cannot find the path specified.`; `-X`, `-G`: `Error: open  : ...`; `-l`: `Error: opening log file: open  : ...` | 1 |
| `-np -i ' ' t` | the listing of `t` | 0 |
| `--db` naming a database with a table `foo` | `Error: refusing to use other.sqlite as the database: it holds the table "foo", which gdu does not create` | 1 |
| `--db` naming a truncated database | `Error: refusing to use tr.sqlite as the database: database disk image is malformed (11)` | 1 |
| `-np --db t/c/x.yaml/z.sqlite t` | `Error: creating sqlite analyzer: failed to create parent directory for SQLite database: mkdir t\c\x.yaml: The system cannot find the path specified.` (OS error text) | 1 |
| `-np -l t t` | `Error: opening log file: open t: is a directory` | 1 |
| `-np -l no/x t` | `Error: opening log file: open no/x: The system cannot find the path specified.` (OS error text) | 1 |
| `-np --write-config --config-file t t` | `Error: error writing config file t: open t: is a directory` | 1 |
| `-np --write-config t` without a home directory | `Error: error writing config file : open : The system cannot find the file specified.` (OS error text) | 1 |

A missing `--config-file` is not an error: gdu prints
`gdu: ignoring the config file: nosuch.yaml: open nosuch.yaml: <OS error text>` on stderr and
carries on (exit 0).

### Control characters in names

gdu writes a name to standard output and standard error as it is, at a terminal too (measured on Linux, ADR-0294), and its terminal UI leaves
control characters out.

Snip differs at a terminal (ADR-0415): C0 controls but tab, DEL and C1 controls in names, link targets, devices, mount points and messages are
written as Go quotes them (`\x1b`, `\n`, `\u009b`), with and without `-c`. A backslash is not doubled, and bidirectional characters stay. Standard
output and standard error are asked about separately: a pipe or a file gets gdu's bytes, and so does `-o-` anywhere.

### Environment and configuration

gdu reads no `GDU_*` variable for its own options. It reads:

- The config file: `--config-file`, else `.gdu.yaml` in the home directory (Go's
  `os.UserHomeDir`: `USERPROFILE` on Windows, measured; `HOME` elsewhere), and the system file
  `/etc/gdu.yaml` on Unix. Keys are the long option names (measured: `no-prefix: true` in
  `USERPROFILE\.gdu.yaml` turned on `--no-prefix`; `HOME` on Windows had no effect).
  `configuration.md` lists every key, including the interactive UI's colours, and the sorting of the UI and the listing.

  `--write-config` (measured, ADR-0279) saves the settings that differ from the defaults and the system file, and every key
  the user's file holds; `{}` when there is none. Comments and unknown settings are lost.
- `NO_COLOR` and `TERM`, for output to a terminal (measured, ADR-0294): `NO_COLOR` set to anything but nothing, or `TERM=dumb`,
  takes the colours away and keeps the terminal's wide columns; `-c` prints the plain form. Output to a pipe is never coloured.
- `GDU_TRASH_PATH` is set by gdu for the trash command it runs (interactive only).

`--log-file` holds Go `slog` text lines, `time=2026-12-23T05:00:00.249-07:00 level=INFO msg=...`: `max cores` (with `-m`),
`runtime flags`, `ignoring mount points` (with `-x`), `settings`, `analyzing` or `reading stored analysis`, then `directory
ignored`, `file ignored by type`, `file excluded by type filter` and `reading` with an error, as the scan meets them. Config
file problems come first. A file that `-T` leaves out is logged only when its name has an extension (measured).

Differential tests must point `--config-file` (or the home variable) at an empty file, so the
developer's own `.gdu.yaml` does not leak in, and must avoid absolute paths and OS error text, or
pin each platform's answer.
