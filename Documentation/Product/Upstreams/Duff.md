# duff (`snip duplicates`)

Upstream: <https://github.com/elmindreda/duff>, pinned at 0.5.2 in `UpstreamVersions.json`.

## Licence

duff is under the zlib/libpng licence, confirmed at tag 0.5.2 on 2026-12-17 from:

- `COPYING`: "duff - Duplicate file finder / Copyright (c) 2005 Camilla Berglund
  <elmindreda@elmindreda.org>", followed by the zlib/libpng licence text.
- `README`, "License and copyright": "Duff is licensed under the zlib/libpng license."
- The header of every `src/duff*.c` file, which repeats the licence.

`src/sha1.c`, `sha256.c`, `sha384.c` and `sha512.c` come from sha-asaddi, "Copyright (c)
2001-2003 Allan Saddi", under a BSD-2-Clause licence. Snip uses `System.Security.Cryptography`
for the digests and takes nothing from those files. GitHub's licence detection reports
`NOASSERTION` because the licence sits in `COPYING`, a name it does not recognise.

The attribution Snip ships is in `Original/Duff/Snip.Duff.UnitLibrary/CLAUDE.md`.

## How the port is made

**The port may read duff's source** and translate it to C#. The zlib licence allows altered
versions that are plainly marked as altered and keep the notice. duff publishes no release
binary (ADR-0015) and this repository builds no C, so there is no pinned binary to measure: the
inventory below is read from the 0.5.2 source tag (`src/duff.c`, `src/duffutil.c`,
`src/duffdriver.c`, `man/duff.1`), and that tag's code is the oracle until a binary built from it
exists (ADR-0032). duff's differential tests run against a 0.5.2 built from the tag in a Linux container
(ADR-0195) and end Inconclusive elsewhere.

## Invocation

`duff [-0HLPaepqrtz] [-d function] [-f format] [-l size] [file ...]`, `duff -h`, `duff -v`.
Options are parsed with the C library's `getopt` and the string `0HLPad:ef:hl:pqrtvz`: single-letter
options, bundled (`-rz`), an argument attached or separate (`-dsha256`, `-d sha256`), and `--` ends the
options. POSIX `getopt` stops at the first operand; glibc's, which snip follows (ADR-0042), takes operands anywhere and prints `duff: invalid option -- 'x'` or `duff: option requires an argument -- 'd'`. With no file operand, duff reads file names from standard
input, one per line (or null-terminated with `-0`), trailing slashes removed. A name ends at its first NUL, and an empty
name is skipped. On Windows, which duff has no build for, snip also accepts lines that end in CR LF (ADR-0382).

## Options

| Option | duff 0.5.2 behaviour |
|---|---|
| `-0` | Read file names from stdin and write them terminated by a null character, not a newline. |
| `-H` | Follow symbolic links named on the command line. A followed link to a file is read; one to a directory is passed over without a word, although `-h` says it is followed. |
| `-L` | Follow all symbolic links. A followed link to a directory is passed over, as under `-H`. |
| `-P` | Follow no symbolic links (the default). The last of `-H`, `-L`, `-P` wins. |
| `-a` | Include hidden files (names starting with `.`) when searching recursively. |
| `-d function` | Digest: `sha1` (default), `sha256`, `sha384` or `sha512`, compared case-insensitively. Anything else: `duff: <arg> is not a supported digest function` on stderr, exit 1. |
| `-e` | Excess mode: list all but one file of each cluster, with no cluster headers. |
| `-f format` | Cluster header format. `%n` file count, `%i` cluster index (from 1), `%s` size in bytes, `%d` or `%c` digest in lower-case hex, `%%` a percent sign; any other `%` followed by a printable or space character prints as written. Default `%n files in cluster %i (%s bytes, digest %d)`, or `%n files in cluster %i (%s bytes)` with `-t`. |
| `-h` | Print usage and the bug report line on stdout, exit 0. |
| `-l size` | Minimum file size that turns on sampling (comparing a 4096-byte sample before the full digest). Default 0. A value `strtoull` cannot read prints the warning `duff: Ignoring invalid sample limit <arg>` and keeps the default. |
| `-p` | Physical mode: files that are hard links to the same inode are not reported as duplicates. |
| `-q` | Quiet: suppress warnings and error messages. |
| `-r` | Search directories named as operands recursively; without it a directory operand is skipped with the warning `duff: <path> is a directory; skipping`. Other non-regular files (named pipe, device, socket) are skipped with a warning of the same form. A symbolic link that is not followed is passed over without a word. |
| `-t` | Thorough: compare files byte by byte instead of trusting the digest. With a `-f` format that uses `%d`, duff prints `duff: Digest (%d) is not calculated in thorough mode (-t)` and exits 1. |
| `-v` | Print the version (`duff 0.5.2`) and copyright lines on stdout, exit 0. |
| `-z` | Do not report empty files. |
| any other | Print usage and the bug report line on stdout, exit 1 (`getopt` writes its own diagnostic to stderr first). |

`-h` prints exactly:

```
Usage: duff [-0HLPaepqrtz] [-d function] [-f format] [-l size] [file ...]
       duff -h
       duff -v
Options:
  -0  read and write file names terminated by a null character
  -H  follow symbolic links to directories on the command line
  -L  follow all symbolic links to directories
  -P  do not follow any symbolic links (default)
  -a  include hidden files when searching recursively
  -d  the message digest function to use: sha1 sha256 sha384 sha512
  -e  excess mode; list all but one file from each cluster (no headers)
  -f  format for cluster headers
  -h  show this help
  -l  the minimum size that activates sampling
  -q  quiet; suppress warnings and error messages
  -p  physical mode; do not report multiple links as duplicates
  -r  search recursively through specified directories
  -t  thorough; force byte-by-byte comparison of files
  -v  show version information
  -z  do not report empty files
Report bugs to <elmindreda@elmindreda.org>
```

`-v` prints:

```
duff 0.5.2
Copyright (c) 2005 Camilla Berglund <elmindreda@elmindreda.org>
duff contains shaX-asaddi
Copyright (c) 2001-2003 Allan Saddi <allan@saddi.com>
```

## Output

For each cluster of files with identical contents, duff prints the header from `-f` and then
each file name on its own line (or null-terminated with `-0`). With `-e` it prints every file of
the cluster but one and no header. Warnings and errors go to stderr as `duff: <message>`.

### Control characters in names

duff writes a name to standard output and standard error as it is, at a terminal too (measured on Linux).

Snip differs at a terminal (ADR-0415): C0 controls but tab, DEL and C1 controls in names, also with `-e` and `-0`, and in whatever a warning or
error quotes, are written as `snip find` writes them (`\x1B`, `\x0A`, `\x9B`). A backslash is not doubled, and bidirectional characters stay. The
header of `-f` is the user's own text and is never changed. Standard output and standard error are asked about separately: a pipe or a file
gets duff's bytes.

### Names that are not UTF-8

duff's names are bytes. So are snip's on Linux and macOS (ADR-0467): directories are read, arguments and standard input are taken and files are opened by
their bytes, and the report and the warnings write them as they came. A file named `bad` + `FF` is so listed like any other, and is never taken for the file
named `bad` + U+FFFD beside it. At a terminal a byte 80 to 9F is written as `\x9B`, as the control character it can be taken for.

### Names that could be another file's

Some files snip leaves out, so that `-e` never names a file that is no copy (ADR-0447). Each gives a warning unless `-q` is given, and the exit code stays 0:

- **The .NET API and the MCP server** take only text, where a byte that is not UTF-8 would be U+FFFD. There such a file, or a folder with all it holds, is left
  out: `duff: d/bad\xFF is a name that is not valid Unicode; skipping`.
- **On Windows** a name with half a surrogate pair is left out in the same way, at the command line too.
- **Given as an argument or on standard input, a path that holds U+FFFD** is left out, a real one too, because what wrote it may have lost another name:
  `... is a name that may stand for another file's, because it holds U+FFFD; skipping`. duff reads it. Search the folder above it with `-r` instead: a name
  found that way is listed.

## Exit codes

| Code | When |
|---|---|
| 0 | The run finished, whether or not duplicates were found; `-h`; `-v`. Warnings about unreadable files or skipped directories do not change it. |
| 1 | An unknown option or a missing option argument, an unsupported `-d` digest, `%d` in a `-t` header format, or a fatal internal error (`error()` exits with `EXIT_FAILURE`). |

## Environment variables

duff reads no environment variable of its own. It calls `setlocale(LC_ALL, "")` and gettext, so
`LC_ALL`, `LC_MESSAGES` and `LANG` select a translation of its messages when one is installed.
Snip prints the untranslated English text, which is what duff prints in the C or POSIX locale and
in any locale without a duff catalogue.

## Parts

| Library | Part |
|---|---|
| `Snip.Duff.Grouping.UnitLibrary` | Candidate grouping: buckets by size, `-z`, `-p`, sampling above `-l`, digests with `-d`, clusters. |
| `Snip.Duff.Verification.UnitLibrary` | Byte-by-byte verification with `-t`, and the report: headers from `-f`, `-e`, `-0`. |
| `Snip.Duff.UnitLibrary` | `DuffCommand`: getopt parsing, `-h`, `-v`, errors, operands or stdin names, `-r`, `-a`, `-H`/`-L`/`-P`, `-q`, exit codes. |
