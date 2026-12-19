# snip --ai-help all

## snip view

Display files with syntax highlighting and line decorations

- Upstream: bat (https://github.com/sharkdp/bat)
- Status: ported

## snip view (bat 0.27.0)

Usage: `snip view [options] [file]...` - bat's own options, output and exit codes, as bat runs
with standard output not a terminal (a pipe or a file). With no file, or `-`, it reads standard
input. Undecorated (the default when piped) each file is written as it is, byte for byte.
Options also come from the config file (`--config-file` prints its path), `BAT_OPTS` and the
`BAT_STYLE`, `BAT_TABS`, `BAT_WIDTH` and `BAT_THEME` variables; the command line wins.

Options:
- `-A`, `--show-all`: draw non-printable characters (`␊` for a line feed, a tab after one character as `├─┤`);
  `--nonprintable-notation <unicode|caret>`; `--binary <no-printing|as-text>`.
- `-n`, `--number` and `-b`, `--number-nonblank`: number the lines (even when piped).
- `--decorations <auto|never|always>`: `always` draws the `--style` components when piped.
- `--style <components>`: `default`, `full`, `plain`, `auto`, `changes` (Git change markers),
  `header`, `header-filename`, `header-filesize`, `grid`, `rule`, `numbers`, `snip`; a list
  of `+name`/`-name` changes the one before it. `-p`, `--plain` is `--style=plain`.
- `--terminal-width <width|+N|-N>`: the width decorations and wrapping use (79 by default
  when piped); `--wrap <auto|never|character|word>`, `-S`, `--chop-long-lines`.
- `--tabs <T>`: tab width once decorations are on (default 4; tabs pass through undecorated).
- `-r`, `--line-range <N:M>` (repeatable; `N:`, `:M`, `-N:`, `N:+C`, `N::C` forms):
  print only these lines. `-d`, `--diff` with `--diff-context <N>`: only lines changed
  against the Git index, with N lines around them.
- `-s`, `--squeeze-blank` and `--squeeze-limit <N>`: squeeze runs of empty lines.
- `-E`, `--quiet-empty`: print nothing for an empty input.
- `--strip-ansi <never|always|auto>`, `--sanitize <never|always|auto>`: escape sequences in content.
- `-l`, `--language`, `-m`, `--map-syntax <glob:syntax>`, `--ignored-suffix`,
  `--fallback-syntax`, `--file-name <name>` (the name a header shows, one per file).
- `-L`, `--list-languages` and `--list-themes`; `--theme`, `--theme-dark`, `--theme-light`.
- `-V`, `--version`; `-h` and `--help`; `--completion <bash|fish|zsh|ps1>`;
  `--config-file`, `--config-dir`, `--cache-dir` print a path.
- `-u`, `-P`, `-pp`, `--paging=never|auto` and `--pager` are accepted; nothing is paged when piped.

Not yet ported (exit 2, "not yet ported from bat"): colour (`-f`, `--color=always`, and so
syntax highlighting, `-H` and themes in the output), `--paging=always`, `--diagnostic`,
`--acknowledgements`, `--generate-config-file`, decorated `--list-languages` and `snip view cache`.

Exit codes:
- 0: every input printed.
- 1: an input could not be read (`[bat error]: 'x': ...` on stderr; the other inputs still
  print), an unknown `-l` language, or a bad `-r`, `-H` or `--map-syntax` value.
- 2: the command line is not valid (clap's error and usage), or asks for what is not yet ported.

## snip csv

Filter, convert and summarise CSV data

- Upstream: csvkit (https://github.com/wireservice/csvkit)
- Status: ported

## snip csv (csvkit 2.2.0)

Usage: `snip csv <tool> [arguments]` - the first operand is the csvkit executable's own name
(`csvcut`, not `cut`) and the rest are that tool's own arguments, output and exit codes:
`snip csv csvcut -c 1,3 data.csv` behaves as `csvcut -c 1,3 data.csv`. Messages name the tool
(`csvcut: error: ...`). With no `FILE`, or `-`, a tool reads standard input. No tool, or a name
that is not a csvkit tool: a usage line naming the tools on standard error, exit 2.

Tools:
- `csvclean`: report and fix common errors. `--length-mismatch`, `--empty-columns`,
  `-a`/`--enable-all-checks`, `--omit-error-rows`, `--label LABEL`, `--header-normalize-space`,
  `--join-short-rows`, `--separator`, `--fill-short-rows`, `--fillvalue`. Exits 1 when it found an error.
- `csvcut`: select columns. `-n`/`--names`, `-c`/`--columns`, `-C`/`--not-columns`,
  `-x`/`--delete-empty-rows`.
- `csvformat`: write another CSV dialect. `-E`/`--skip-header`, `-D`/`--out-delimiter`,
  `-T`/`--out-tabs`, `-A`/`--out-asv`, `-Q`/`--out-quotechar`, `-U`/`--out-quoting`,
  `-B`/`--out-no-doublequote`, `-P`/`--out-escapechar`, `-M`/`--out-lineterminator`.
- `csvgrep`: filter rows by column values. `-n`/`--names`, `-c`/`--columns` (required),
  `-m`/`--match`, `-r`/`--regex`, `-f`/`--file`, `-i`/`--invert-match`, `-a`/`--any-match`.
- `csvjoin`: SQL-like join of `FILE ...`. `-c`/`--columns`, `--outer`, `--left`, `--right`.
- `csvjson`: CSV to JSON or GeoJSON. `-i`/`--indent`, `-k`/`--key`, `--lat`, `--lon`, `--type`,
  `--geometry`, `--crs`, `--no-bbox`, `--stream`.
- `csvlook`: a Markdown-compatible fixed-width table. `--max-rows`, `--max-columns`,
  `--max-column-width`, `--max-precision`, `--no-number-ellipsis`.
- `csvsort`: sort rows. `-n`/`--names`, `-c`/`--columns`, `-r`/`--reverse`, `-i`/`--ignore-case`.
- `csvstack`: stack rows of `FILE ...`. `-g`/`--groups`, `-n`/`--group-name`, `--filenames`.
- `csvstat`: statistics per column. `--csv`, `--json`, `-i`/`--indent`, `-n`/`--names`,
  `-c`/`--columns`, one of `--type`, `--nulls`, `--non-nulls`, `--unique`, `--min`, `--max`, `--sum`,
  `--mean`, `--median`, `--stdev`, `--len`, `--max-precision`, `--freq`, `--count`; `--freq-count`,
  `--decimal-format` (default `%.3f`), `-G`/`--no-grouping-separator`.
- `in2csv`: convert to CSV. `-f`/`--format` (`csv`, `dbf`, `fixed`, `geojson`, `json`, `ndjson`, `xlsx`;
  `xls` is not yet ported and ends in exit 1), `-s`/`--schema`, `-k`/`--key`, `-n`/`--names`,
  `--sheet`, `--write-sheets`, `--use-sheet-names`, `--reset-dimensions`, `--encoding-xls`.
- Not yet ported (exit 2, "snip csv <tool>: not yet ported from csvkit."): `csvsql`, `sql2csv`, `csvpy`.

Common options (a tool may drop some): `-d`/`--delimiter`, `-t`/`--tabs`, `-q`/`--quotechar`,
`-u`/`--quoting`, `-b`/`--no-doublequote`, `-p`/`--escapechar`, `-z`/`--maxfieldsize`,
`-e`/`--encoding` (default `PYTHONIOENCODING`, else `utf-8-sig`), `-L`/`--locale`, `-S`/`--skipinitialspace`,
`--blanks`, `--null-value`, `--date-format`, `--datetime-format`, `--no-leading-zeroes`,
`-H`/`--no-header-row`, `-K`/`--skip-lines`, `-v`/`--verbose`, `-l`/`--linenumbers`, `--add-bom`, `--zero`,
`-V`/`--version` (`<tool> 2.2.0`), `-h`/`--help`. The tools that infer types (csvjoin, csvjson, csvlook,
csvsort, csvstat, in2csv) add `-y`/`--snifflimit` and `-I`/`--no-inference`. Column lists take names,
1-based indices (0-based with `--zero`) and ranges (`3-5`). Long options may be abbreviated to a unique prefix.

Exit codes:
- 0: success, `-h`, `-V` and `-n` listings.
- 1: an error ended the run (`<ExceptionType>: <message>` on standard error, a full traceback with `-v`),
  or csvclean found an error.
- 2: an argument error (`usage: <tool> ...` then `<tool>: error: ...`), no tool or an unknown tool,
  or a tool not yet ported.

## snip duplicates

Report groups of files with identical contents

- Upstream: duff (https://github.com/elmindreda/duff)
- Status: ported

## snip duplicates (duff 0.5.2)

Usage: `snip duplicates [-0HLPaepqrtz] [-d function] [-f format] [-l size] [file ...]`,
`snip duplicates -h`, `snip duplicates -v` - duff's own options, output and exit codes.
Reports clusters of files with identical contents: a header line, then each file name.
With no file operand, file names are read from stdin, one per line (null-terminated with
`-0`). Options may be bundled (`-rz`) and take their argument attached or as the next word.

Options:
- `-0`: read and write file names terminated by a null character.
- `-H`: follow symbolic links named on the command line; `-L`: follow all symbolic links;
  `-P`: follow none (the default). A followed link to a directory is skipped.
- `-a`: include hidden files (names starting with `.`) when searching recursively.
- `-d function`: the digest, `sha1` (default), `sha256`, `sha384` or `sha512`.
- `-e`: excess mode; list all but one file from each cluster, no headers.
- `-f format`: the cluster header; `%n` files, `%i` cluster index, `%s` size in bytes,
  `%d` (or `%c`) digest, `%%` a percent sign. Empty for no header. Default
  `%n files in cluster %i (%s bytes, digest %d)`, or without the digest under `-t`.
- `-h`: print usage and exit 0. `-v`: print the version and exit 0.
- `-l size`: the minimum size that activates sampling; an invalid value is warned about and ignored.
- `-p`: physical mode; do not report hard links to one file as duplicates.
- `-q`: quiet; suppress warnings about skipped and unreadable files.
- `-r`: search directories recursively; without it a directory is skipped with a warning.
- `-t`: thorough; compare files byte by byte instead of by digest.
- `-z`: do not report empty files.

Exit codes: 0 on success, whether or not duplicates were found and even when files were
skipped; 1 for an unknown option or a missing option argument (usage is printed), an
unsupported `-d` digest, or `%d` in a `-t` header format.

## snip list

List directory contents with metadata, sorting and tree views

- Upstream: eza (https://github.com/eza-community/eza)
- Status: ported

## snip list (eza 0.23.5)

Usage: `snip list [options] [FILE]...` - eza's own options, output and exit codes. Lists each FILE (a
directory's contents, or a file itself). With no FILE it lists `.` when standard input is a terminal, and
otherwise reads the paths from standard input, one per line (`--stdin` forces this; `EZA_STDIN_SEPARATOR`
changes the separator) - so from a script or an agent, always name the paths.

Options that work today:
- Layout: `-1`/`--oneline`, `-l`/`--long`, `-G`/`--grid` (default; one name per line when no width is known),
  `-x`/`--across`, `-w`/`--width COLS`, `-R`/`--recurse`, `-T`/`--tree`, `-L`/`--level DEPTH`, `--follow-symlinks`.
- Display: `-F`/`--classify [WHEN]`, `--absolute [on|off|follow]`, `--color [WHEN]`,
  `--color-scale [all|age|size]`, `--color-scale-mode fixed|gradient`, `--icons [WHEN]`, `--hyperlink [WHEN]`,
  `--no-quotes`. WHEN is `always`, `auto` or `never`; an optional value takes the next argument, so write `--icons=always`.
- Filtering: `-a`/`--all` (twice adds `.` and `..`), `-A`/`--almost-all`, `-d`/`--treat-dirs-as-files`,
  `-D`/`--only-dirs`, `-f`/`--only-files`, `--show-symlinks`, `--no-symlinks`, `-I`/`--ignore-glob 'GLOB|GLOB'`.
- Sorting: `-s`/`--sort name|Name|.name|.Name|size|ext|Ext|date|age|changed|accessed|created|type|none`,
  `-r`/`--reverse`, `--group-directories-first`, `--group-directories-last`.
- Long view: `-h`/`--header`, `-i`/`--inode`, `-o`/`--octal-permissions`, `-H`/`--links`, `-b`/`--binary`,
  `-B`/`--bytes`, `-S`/`--blocksize`, `-g`/`--group`, `-n`/`--numeric`, `-t`/`--time FIELD`, `-m`, `-u`,
  `--changed`, `-U`, `--time-style default|iso|long-iso|full-iso|relative|+FORMAT`, `-O`/`--flags`, `-Z`/`--context`,
  `--no-permissions`, `--no-filesize`, `--no-user`, `--no-time`, `--no-git`. On Windows the permissions column
  shows file attributes and there is no inode, links, blocks, user or group column.
- `-?`/`--help`, `-v`/`--version`.
Environment: `COLUMNS`, `NO_COLOR`, `LS_COLORS`, `EZA_COLORS`, `EZA_ICONS_AUTO`, `EZA_ICON_SPACING`,
`EZA_MIN_LUMINANCE`, `EZA_STRICT`, `EZA_STDIN_SEPARATOR` (each `EZA_` variable falls back to `EXA_`).
Not yet ported (exit 2 with a message): `--code`, `--loc`, `--git`, `--git-repos`, `--git-repos-no-status`,
`--git-ignore`, `--total-size`, `-M`/`--mounts`, `-@`/`--extended`, `-X`/`--dereference`, `--smart-group`,
`--short-nix`.

Example: `snip list -1 --group-directories-first src` prints the directories of `src`, then its files, one per line.

Exit codes: 0 success (an empty listing too); 2 a command-line error (unknown option, invalid value; eza's
message on stderr), a FILE that does not exist (`"nosuch": <OS message> (os error 2)` on stderr; the other
FILEs are still listed) or an option not yet ported; 3 strict mode (`EZA_STRICT` set) refusing options that do
not combine, `-T` with `-aa`, or an invalid `COLUMNS` or `EZA_ICON_SPACING`.

## snip find

Find files and directories by name, type, size and time, honouring ignore files

- Upstream: fd (https://github.com/sharkdp/fd)
- Status: ported

## snip find (fd 10.5.2)

Usage: `snip find [options] [pattern] [path]...` - fd's own options, output and exit codes.
The pattern is a regular expression matched against each file name, smart case
(case-insensitive unless it holds an uppercase letter). Hidden entries and entries
ignored by `.gitignore`, `.ignore` and `.fdignore` are skipped. Results are printed in
ordinal name order, depth first.

Options:
- `-H`, `--hidden`: include hidden files and directories.
- `-I`, `--no-ignore`: do not read `.gitignore`, `.ignore` or `.fdignore`.
- `-g`, `--glob`: the pattern is a glob, not a regular expression.
- `-e`, `--extension <ext>`: keep only files with this extension; repeatable.
- `-t`, `--type <filetype>`: keep only `f`ile, `d`irectory, `l`ink, e`x`ecutable, `e`mpty,
  `s`ocket, `p`ipe, `b`lock-device or `c`har-device entries; repeatable.
- `-d`, `--max-depth <depth>`: descend at most this many levels.
- `--changed-within <date|dur>` (aliases `--change-newer-than`, `--newer`, `--changed-after`):
  keep only entries modified after this time - a duration back from now (`10h`, `1d`,
  `2weeks`), a date `YYYY-MM-DD` with an optional time `HH:MM[:SS]`, or `@` and Unix seconds.
  The last occurrence wins.
- `--changed-before <date|dur>` (aliases `--change-older-than`, `--older`): keep only
  entries modified before this time; the same values. The last occurrence wins.
- `-o`, `--owner <user:group>` (Linux and macOS only, as in fd): keep only entries owned by
  this user and/or group - `user`, `:group` or `user:group`, each a name or a numeric id,
  `!` before either to require a different owner. Symbolic links are checked themselves,
  not their targets. The last occurrence wins. On Windows `-o` is an unknown argument (exit 2).
- `-a`, `--absolute-path`: print absolute paths.
- `-c`, `--color <when>`: `auto` (the default: colour when standard output is a terminal and
  `NO_COLOR` is not set), `always` or `never`. Colours come from `LS_COLORS`, else fd's own
  defaults; directories, extensions and (on Linux and macOS) executables are coloured as fd does.
- `-0`, `--print0`: end each result with NUL instead of a newline.
- `-j`, `--threads <num>`: how many `-x` commands run at once (at least 1; default the number
  of logical CPUs); the search itself runs on one thread, so results come in name order.
- `-x`, `--exec <cmd> [args]... [;]`: run the command once per result instead of printing it;
  the command ends at `;` or the end of the line. Placeholders: `{}` the path, `{/}` its
  file name, `{//}` its parent, `{.}` the path without extension, `{/.}` the file name
  without extension; with none, the path is appended. Paths below the working directory
  start `./`. With more than one thread each command's output is written whole when it ends.
  Repeatable: the commands run in order for each result, stopping at the first that fails.
- `-X`, `--exec-batch <cmd> [args]... [;]`: run the command once with every result as
  arguments (one placeholder at most, never the program itself, else exit 2); a long list
  is split to keep within the platform's command-line limit. Ignored when `-x` is given.
- `--batch-size <size>`: the most results per `-X` run; 0 (the default) for no limit.

Every other fd option is rejected with exit code 2 and "not yet ported from fd".

Exit codes:
- 0: the search ran, whether or not anything matched.
- 1: an error stopped it: an invalid pattern, a time value that is not a valid date or duration,
  or no search path is a directory; or a `-x`/`-X` command failed, exited non-zero or was not found.
- 2: the command line is not valid, or names an option not yet ported.

Example: `snip find -e cs` lists every C# file below the working directory.

## snip fuzzy

Rank lines by fuzzy match against a query

- Upstream: fzf (https://github.com/junegunn/fzf)
- Status: ported

## snip fuzzy (fzf 0.76.0)

Usage: `printf 'a\nb\n' | snip fuzzy -f QUERY [options]` - fzf's own options, output and exit codes.
fzf's headless mode runs today: `-f`/`--filter QUERY` reads candidates from standard input,
prints the matching lines best first and exits. Without `-f` fzf opens its interactive finder,
which snip does not have yet: that reports "not yet ported" and exits 2. Options are read from
`FZF_DEFAULT_OPTS_FILE` and `FZF_DEFAULT_OPTS` before the command line.

Query syntax (extended search): space-separated terms must all match; `|` between terms means OR;
`'term` exact, `^term` prefix, `term$` suffix, `!term` inverse. Smart case: a query with an
uppercase letter is case-sensitive.

Options that change the output:
- `-f`, `--filter <query>`: filter mode (required for now).
- `-e`, `--exact`: exact rather than fuzzy terms. `+x`, `--no-extended`: no query syntax.
- `-i`, `--ignore-case`; `+i`, `--no-ignore-case`; `--smart-case` (default).
- `--literal`: do not normalize latin letters with accents.
- `--scheme <default|path|history>`: scoring scheme; also resets the tiebreak.
- `--algo <v1|v2>`: fuzzy matching algorithm; `v2` (default) finds the best match, `v1` the first.
- `-n`, `--nth <ranges>`: match only these fields. `--with-nth <ranges>`: show only these fields.
  `--accept-nth <ranges>`: print only these fields. `-d`, `--delimiter <str>`: field delimiter
  (default: AWK-style whitespace). Template expressions such as `{1}x` are not yet ported.
- `+s`, `--no-sort`: keep input order. `--tiebreak <length|chunk|pathname|begin|end|index,...>`.
- `--tac`: reverse input order. `--tail <n>`: keep only the last n input lines.
- `--header-lines <n>`: the first n lines are a header, not candidates.
- `--read0` / `--print0`: NUL-separated input / output. `--print-query`: print the query first.
- `--ansi`: strip ANSI colour codes before matching.
- `--version`, `--help`, `--man`: fzf's version line, help text and manual page source (roff,
  starting `.ig`; snip never pipes it to `man`); the last of these wins.
- `--bash`, `--zsh`, `--fish`, `--nushell`: print fzf's key bindings and completion script for that
  shell, byte for byte as fzf 0.76.0 prints it (the script calls `fzf`, not `snip fuzzy`), exit 0.
  They join the last-wins rule of `--version`/`--help`/`--man`, and win over `-f`.
Interactive options (`--height`, `--bind`, `--preview` and the rest) are checked and ignored.

Exit codes: 0 at least one match, 1 no match, 2 an error (the message on stderr, no prefix)
or a mode not yet ported.

## snip disk

Analyse disk usage by directory

- Upstream: gdu (https://github.com/dundee/gdu)
- Status: ported

## snip disk (gdu 6.0.0)

Usage: `snip disk [options] [directory]...` - gdu's own options, output and exit codes, in gdu's
non-interactive mode (used when standard output is not a terminal, or with `-n`). With no
directory the working directory is scanned. A listing shows the directory's direct children,
largest first: a size column, then the name (`/` before a directory's). Several directories are
listed together by their absolute paths. Options also come from gdu's config file
(`--config-file`, else `.gdu.yaml` in the home directory, and `/etc/gdu.yaml` off Windows);
flags override it.

Options:
- `-n`, `--non-interactive`; `-p`, `--no-progress`: run without the terminal UI.
- `-a`, `--show-apparent-size`: apparent sizes instead of disk usage.
- `-s`, `--summarize`: only the total. `-t`, `--top <n>`: the n largest files, by absolute path.
- `--depth <n>`: every item to depth n, by absolute path. `--reverse-sort`: smallest first.
- `-C`, `--show-item-count`: an item count column. `--si`: decimal prefixes (kB);
  `--no-prefix`: raw byte counts; `-k`, `--show-in-kib`: every size in KiB (kB with `--si`).
  `--show-symlink-target`: a listed symbolic link as `name -> target`.
- Environment, read when none of `--si`, `--no-prefix` or `-k` is given: `BLOCK_SIZE` (else
  `BLOCKSIZE`) counts sizes in blocks, rounded up: `1000` or `2k` prints bare counts, a unit
  alone (`k`, `KiB`, `kB` ... `E`, `EB`) prints counts with that unit (`6kB`); `si` turns on
  decimal prefixes; `human-readable` or a value gdu cannot read changes nothing.
- Filters: `-i`, `--ignore-dirs <paths>`; `-I`, `--ignore-dirs-pattern <regexes>`;
  `-X`, `--ignore-from <file>`; `-G`, `--ignore-from-gitignore <file>`; `-H`, `--no-hidden`;
  `-T`, `--type <exts>`; `-E`, `--exclude-type <exts>`; `--min-size <bytes>`;
  `--since`/`--until <RFC3339|YYYY-MM-DD>`; `--max-age`/`--min-age <duration>` (`7d`, `2h30m`).
- `-x`, `--no-cross`: stay on one file system. `-L`, `--follow-symlinks`: count a linked file's
  size. `--sequential`, `-m`, `--max-cores <n>`: how the scan runs.
- `-o`, `--output-file <file|->`: write gdu's JSON export instead of a listing
  (`--output-attrs <list>` picks its attributes); `-f`, `--input-file <file|->`: list an export.
- `-h`, `--help`; `-v`, `--version`; `snip disk help [command]`;
  `snip disk completion bash|zsh|fish|powershell [--no-descriptions]`: gdu's completion scripts.
- Accepted with no effect on the listing, as in gdu: `-c`, `-u`, `-B`, `-M`, `--collapse-path`,
  `--mouse`, `--no-delete` and the other terminal UI options.

Not yet ported (exit 2, "not yet ported from gdu"): the terminal UI (a terminal on standard
output without `-n`, or `--interactive`), `--web`, `--db`, `--read-from-storage`,
`--show-disks`, `--archive-browsing`, `--enable-profiling`, `--self-update`, `--write-config`,
`--log-file`, `--show-annexed-size`, `--exclusive-size` off Windows, an export with `-s`,
`-t` or `--depth`, and the scripts' hidden `__complete` command.

Exit codes:
- 0: the listing, export, help or version was printed; directories that could not be read are
  reported on standard error (`gdu: cannot read directory ...`) and skipped.
- 1: an error, printed as one `Error: ...` line on standard error: an unknown or malformed
  option, a root that does not exist or is nested in another, contradicting options, a bad
  pattern, time value, export file or JSON input.
- 2: an option not yet ported.

Example: `snip disk -np .` lists the working directory's entries by size.

## snip json

Query and transform JSON with the jq language

- Upstream: jq (https://github.com/jqlang/jq)
- Status: ported

## snip json (jq 1.8.2)

Usage: `snip json [options] <filter> [file]...` - jq's own language, options, output and exit
codes, as jq runs with standard input and output not a terminal. With no file, or `-`, it reads
standard input; with no filter the filter is `.`. On Windows output and messages end lines in
CR LF unless `-b` is given, as the Windows jq build does; elsewhere LF.

Options:
- Input: `-n`, `--null-input` (run once on `null`; `input`/`inputs` still read); `-R`,
  `--raw-input` (each line a string); `-s`, `--slurp` (all inputs as one array, or one string
  with `-R`); `--stream`, `--stream-errors`; `--seq` (application/json-seq).
- Output: `-c`, `--compact-output`; `--tab`; `--indent n` (-1 to 7); `-r`, `--raw-output`;
  `-j`, `--join-output`; `--raw-output0`; `-a`, `--ascii-output`; `-S`, `--sort-keys`;
  `-C`, `--color-output` (colours from `JQ_COLORS`); `-M`, `--monochrome-output`;
  `--unbuffered`; `-b`, `--binary`.
- Program and variables: `-f`, `--from-file file`; `-L dir`, `-Ldir`, `--library-path dir`
  (modules for `import`/`include`; default `~/.jq`, `$ORIGIN/../lib/jq`, `$ORIGIN/../lib`);
  `--arg name value`; `--argjson name json`; `--slurpfile name file`; `--rawfile name file`;
  `--args` and `--jsonargs` (the remaining operands are `$ARGS.positional`).
- `-e`, `--exit-status`: the exit code follows the last output.
- `-h`, `--help`; `-V`, `--version`; `--build-configuration`; `--` ends the options.
- Environment: `JQ_COLORS`; `HOME` (and on Windows `USERPROFILE`) for `~/.jq`; `env` and `$ENV`.

Not yet ported (exit 2, "not yet ported from jq"): `--run-tests`, `--debug-dump-disasm` and
`--debug-trace`.

Exit codes:
- 0: success; with `-e`, the last output was neither `false` nor `null`.
- 1: with `-e`, the last output was `false` or `null`.
- 2: a usage error, or an input file, `-f` file or argument file could not be opened.
- 3: the program does not compile (`jq: error: ...`, `jq: 1 compile error`).
- 4: with `-e`, there was no output.
- 5: a runtime error (`jq: error (at <stdin>:0): ...`), an input parse error, or `halt_error`.
- n: `halt_error(n)`.

## snip data

Transform records in CSV, TSV, JSON and other formats

- Upstream: Miller (https://github.com/johnkerl/miller)
- Status: ported

## snip data (Miller 6.24.0)

Usage: `snip data [main flags] verb [verb flags] [then verb [verb flags] ...] [file]...` - mlr's own
command line, output bytes and exit codes. With no file it reads standard input; `-n` reads none.
A verb is required: a file name where the verb belongs is reported as an unknown verb. Verbs chain
with `then`; main flags may also follow the chain after `--`. Output lines end in LF on every
platform, as mlr's do.

Main flags:
- Formats: `--icsv --itsv --ijson --ijsonl --idkvp --inidx --ixtab --ipprint --imd` (input),
  `--ocsv --otsv --ojson --ojsonl --odkvp --onidx --oxtab --opprint --omd` (output), `--csv`,
  `--tsv`, `--json`, `-i fmt`, `-o fmt`, `--io fmt`, and the `--X2Y` savers (`--c2j`, `--c2p`,
  `--t2j`, `--j2c`, ...). Default DKVP in and out. YAML, box, DCF, recutils, USV/ASV and gen are not
  yet ported (exit 2).
- Separators: `--fs --ifs --ofs --ps --ips --ops --rs --irs --ors` (names such as `comma`,
  `semicolon`, `tab`, `space`), `--ifs-regex`, `--ips-regex`, `--repifs`.
- CSV/TSV: `--implicit-csv-header`/`--hi`, `--headerless-csv-output`/`--ho`, `-N`,
  `--allow-ragged-csv-input`, `--lazy-quotes`, `--quote-all`.
- JSON: `--jvstack`, `--no-jvstack`, `--jlistwrap`, `--no-jlistwrap`, `--jvquoteall`.
- PPRINT, XTAB, Markdown: `--barred`, `--barred-unicode`, `--barred-input`, `--right`,
  `--right-align-numeric`, `--xvright`, `--md-aligned`.
- Flatten: `--flatsep`, `--no-auto-flatten`, `--no-auto-unflatten`.
- Comments: `--pass-comments`, `--skip-comments`, `--pass-comments-with x`, `--skip-comments-with x`.
- Other: `-n`, `--from file`, `--mfrom files --`, `--files file`, `-s file`, `--norc`, `--profile name`,
  `--tz`, `--seed`, `-O`, `--no-dedupe-field-names`, `--records-per-batch`.
- `.mlrrc`: `MLRRC` (or `$HOME/.mlrrc`, then `./.mlrrc`) is read as mlr reads it; `MLRRC=__none__`
  reads none.
- Information: `--version`, `--bare-version`, `-h`/`--help`, `-l` (the verb list), `snip data help`,
  `snip data help verb <name>...`, `snip data version`, `snip data <verb> --help`.
- Not yet ported (exit 2, "not yet ported from Miller"): `-I`, `--prepipe`, `--prepipex`,
  `--gzin`/`--bz2in`/`--zin`/`--zstdin`, `-S`, `-A`, `--ofmt` (and `MLR_OFMT`), `--load`, `--mload`,
  `--nr-progress-mod`, `-C`, `--no-auto-unsparsify`, `--errors-json`, `--time`, and the other help
  flags (`-L`, `-f`, `-F`, `-k`, `-K`, `help <topic>`).

Verbs ported: cat, head, tail, cut, having-fields, label, rename, reorder, sort, uniq, nothing,
join, reshape, nest, unsparsify, fill-down, fill-empty, sec2gmt, stats1, stats2, count,
count-distinct, merge-fields, top, step, put, filter (Miller's DSL, with `-f`, `-e`, `-s`, `-q`,
`-x`, `-v`, `-S`, `-w`, `-z` and redirects `> >> |` to files and commands). Miller's other verbs
answer `snip data: verb <name> is not yet ported from Miller.` (exit 2).

Examples:
- `snip data --icsv --ojson cat in.csv`
- `snip data --icsv --opprint head -n 1 then put '$c=$a+$b' in.csv`
- `snip data --c2p sort -nr x then head -n 3 in.csv`

Exit codes:
- 0: success (also no records out, help and version).
- 1: every error mlr reports, as `mlr: ...` or `mlr <verb>: ...` on standard error: an unknown flag
  or verb, a bad flag value, a DSL parse or runtime error, an input that cannot be opened (the
  operating system's text) or is malformed.
- 2: a part of Miller not yet ported; or where mlr itself panics (`head -n` with no value).

## snip search

Search file contents recursively for a pattern, honouring ignore files

- Upstream: ripgrep (https://github.com/BurntSushi/ripgrep)
- Status: not yet ported
- `snip search` exits 2 with a message on standard error until it is ported.

## Exit codes

A ported command returns its upstream's own exit codes. Snip itself returns:

- `0`: success (`--help`, `--version`, `--ai-help`).
- `2`: the command line was not understood (an unknown command or `--ai-help` category), or the command is not yet ported. A message goes to standard error.

## Output

- Standard output carries results only; standard error carries diagnostics only.
- `--output text` (the default) writes the upstream's own text output, byte for byte.
- `--output json` writes one JSON value per line: Snip's extension where the upstream has no JSON output. The value is written exactly as `text` or `json`.
