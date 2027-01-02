# snip --ai-help all

## snip view (bat 0.27.0)

Display files with syntax highlighting and line decorations

- Upstream: bat (https://github.com/sharkdp/bat)
- Status: ported

Usage: `snip view [options] [file]...` - bat's own options, output and exit codes. With no file,
or `-`, it reads standard input and prints each line as it arrives. Piped or redirected, each file is written as it is, byte for byte.
The .NET API and the MCP server give text, where bytes that are not UTF-8 read as U+FFFD.
On Windows the command expands `*`, `?`, `[a-z]` and `**` itself, unless they are in double quotes; the API and the MCP server take them as names.
At a terminal the default is a pager (`less -R -F -K`), colour (unless `NO_COLOR` is set), a grid with line
numbers and a header, and wrapped lines; `-pp` prints plain text with no pager, in colour. Control characters in
a file reach the terminal, except with `-A` or `--sanitize=auto`.
Options also come from the config file for every user (`C:\ProgramData\bat\config` on Windows, else `/etc/bat/config`),
then the user's (`--config-file` prints its path), or from `BAT_OPTS` in place of both, and from the
`BAT_STYLE`, `BAT_TABS`, `BAT_WIDTH` and `BAT_THEME` variables; the command line wins.

Options:
- `-A`, `--show-all`: draw non-printable characters (`␊` for a line feed, a tab after one character as `├─┤`);
  `--nonprintable-notation <unicode|caret>`; `--binary <no-printing|as-text>`.
- `-n`, `--number` and `-b`, `--number-nonblank`: number the lines; piped too, but then only from the command line, not from a config file or `BAT_OPTS`.
- `--decorations <auto|never|always>`: `always` draws the `--style` components when piped.
- `--style <components>`: `default`, `full`, `plain`, `auto`, `changes` (Git change markers),
  `header`, `header-filename`, `header-filesize`, `grid`, `rule`, `numbers`, `snip`; a list
  of names with a plus or minus sign before each changes the one before it. `-p`, `--plain` is `--style=plain`.
- `--terminal-width <width>`: the width decorations and wrapping use, or with a plus or minus sign how much
  more or less than the default (the terminal's; when piped 80, and 79 on Windows); `--wrap <auto|never|character|word>`, `-S`, `--chop-long-lines`.
- `--tabs <T>`: tab width once decorations or a pager are on (default 4; tabs pass through otherwise).
- `-r`, `--line-range <N:M>` (repeatable; also `N:`, `:M`, `N:+C`, `N::C`, and `--line-range=-5:` for the last 5 lines):
  print only these lines. `-d`, `--diff` with `--diff-context <N>`: only lines changed
  against the Git index, with N lines around them.
- `-s`, `--squeeze-blank` and `--squeeze-limit <N>`: squeeze runs of empty lines.
- `-E`, `--quiet-empty`: print nothing for an empty input.
- `--strip-ansi <never|always|auto>`, `--sanitize <never|always|auto>`: escape sequences in content.
- `-l`, `--language`, `-m`, `--map-syntax <glob:syntax>`, `--ignored-suffix`,
  `--fallback-syntax`, `--file-name <name>` (the name a header shows, one per file).
- `-L`, `--list-languages`: `Name:ext,ext` lines, or once decorations or colour are on (`-n`, `--decorations=always`,
  `--color=always`) a table wrapped to `--terminal-width`.
- `--list-themes`; `--theme`, `--theme-dark`, `--theme-light`.
  `--theme=auto` (the default) asks the terminal whether its background is dark or light when standard output is
  one; `--theme=auto:always` asks even when the output is piped. With no answer within a second it is dark.
- `-f`, `--force-colorization`, or `--color=always` (colour only, no decorations): syntax highlighting in the
  theme's colours, 24-bit when `COLORTERM` is `truecolor` or `24bit` and 8-bit otherwise;
  `--italic-text <always|never>`; `-H`, `--highlight-line <N:M>` marks lines, only in colour.
  `--help` and `--list-themes` are coloured too at a terminal and under `--color=always`. Text of a syntax Snip does
  not bundle (such as INI and F#) has the plain text colour.
- `-V`, `--version`; `-h` and `--help`; `--completion <bash|fish|zsh|ps1>`;
  `--config-file`, `--config-dir`, `--cache-dir` print a path.
- `--paging=always` sends the output through a pager: `--pager <command>`, else `BAT_PAGER`, else `PAGER`, else less.
  `--paging=auto` (the default) pages at a
  terminal only; `--paging=never`, `-P` and a later `-pp` page nothing. `--help` and `-h` are paged unless
  `--paging=never` or `-P` is given. A pager that is not found gives a warning and the text is printed unpaged.
- `--pager=builtin`: bat's own pager. At a terminal it shows the text until `q` or Ctrl+C, with less's usual keys (arrows, `j`,
  `k`, `d`, `u`, space, `g`, `G`, Home, End, `/`, `?`, `n`, `p`) and then exits 0, whatever input failed. Elsewhere nothing
  is printed. It needs a user at the keyboard: do not use it from a script.
- `--set-terminal-title`: when the output is paged, first set the terminal title to `bat: ` and the input names.
- `-u`, `--unbuffered`: print pieces of a line of standard input as they arrive; no line numbers.
- `--diagnostic`: a Markdown report of the system, the environment variables bat reads (with their values), the config
  file and the pager, for a bug report; read it before you share it.
- `--acknowledgements`: the licence notices of bat and of the syntaxes and themes Snip bundles.
- `--generate-config-file`: write a config file of commented examples; asks on standard input before it replaces one.
- `snip view cache --build`: read your own `.sublime-syntax` and `.tmTheme` files from `syntaxes` and `themes` in the config
  directory (`--source <dir>` for another one) and keep them in `snip-assets.bin` in the cache directory (`--target <dir>`).
  `-l`, `--list-languages`, `--theme` and `--list-themes` then find them. `--blank` leaves the built-in ones out. Build again
  after changing a file. With such files and no cache yet, any run builds it by itself and says so on stderr.
  `--no-custom-assets` uses the built-in ones only and builds nothing.
- `snip view cache --clear`: delete `snip-assets.bin`, and nothing else, from the cache directory (`--target <dir>`); bat's own
  cache files are never read, written or deleted. `snip view cache` alone, `-h` or `--help` print its help.
- Where the working directory has a file or folder named `cache`, there is no `cache` subcommand, as in bat: `cache` is then
  a FILE, and `snip view cache --clear` is an error. Run the subcommand from another directory.

Not yet ported (exit 2, "not yet ported from bat"): `snip view cache --build --acknowledgements`.

Exit codes:
- 0: every input printed.
- 1: an input could not be read (`[bat error]: 'x': ...` on stderr; the other inputs still
  print), an unknown `-l` language, a bad `-r`, `-H` or `--map-syntax` value,
  a pager that is refused (`bat`, `snip`) or cannot be parsed, a config file or cache that cannot be written, a custom syntax that cannot be read,
  or a cache that another version of Snip built.
- 2: the command line is not valid (clap's error and usage), or asks for what is not yet ported.

## snip csv (csvkit 2.2.0)

Filter, convert and summarise CSV data

- Upstream: csvkit (https://github.com/wireservice/csvkit)
- Status: ported

Usage: `snip csv <tool> [arguments]` - the first operand is the csvkit executable's own name
(`csvcut`, not `cut`) and the rest are that tool's own arguments, output and exit codes:
`snip csv csvcut -c 1,3 data.csv` behaves as `csvcut -c 1,3 data.csv`. Messages name the tool
(`csvcut: error: ...`). With no `FILE`, or `-`, a tool reads standard input; through the .NET API and the MCP server, a
left-out standard input counts as a terminal, so a tool with no `FILE` answers as at a terminal where nothing is typed. No tool, or a name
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
- `in2csv`: convert to CSV. `-f`/`--format` (`csv`, `dbf`, `fixed`, `geojson`, `json`, `ndjson`, `xls` of
  Excel 5.0 and later, `xlsx`), `-s`/`--schema`, `-k`/`--key`, `-n`/`--names`,
  `--sheet`, `--write-sheets`, `--use-sheet-names`, `--reset-dimensions`, `--encoding-xls`.
- `csvsql`: print `CREATE TABLE` for `FILE ...`, load them into a database, or query them with SQL.
  `-i`/`--dialect`, `--db URL`, `--query` (SQL or a file of it; repeatable, the last result is printed;
  without `--db` it runs in memory on the files), `--insert`, `--prefix`, `--before-insert`, `--after-insert`,
  `--sql-delimiter`, `--tables`, `--no-constraints`, `--unique-constraint`, `--no-create`,
  `--create-if-not-exists`, `--overwrite`, `--db-schema`, `--chunk-size`, `--min-col-len`,
  `--col-len-multiplier`, `--engine-option NAME VALUE`.
- `sql2csv`: run one SQL query on a database and print its rows as CSV. `--db URL` (default an empty
  database in memory), `--query` (else `FILE` or standard input holds the SQL), `-e`/`--encoding`,
  `-H`/`--no-header-row`, `--engine-option NAME VALUE`, `--execution-option NAME VALUE`. It never commits: rows it
  inserts, updates or deletes are undone, but a CREATE or DROP stays, as in csvkit.
- `csvpy`: load `FILE` as a CSV reader, a `--dict` reader or an `--agate` table, reporting its errors. Snip has no
  Python shell, so a file that loads ends in a message saying so and exit 1. `--no-number-ellipsis`.

Databases (`--db`): only sqlite works, `sqlite:///relative.db`, `sqlite:////absolute.db` (Windows:
`sqlite:///C:/dir/x.db`) or `sqlite://` in memory; any other database ends in exit 1. A file that does not exist is
created. csvsql commits once, after its last query, so a run that fails keeps no rows it inserted. As in csvkit, a
table created or dropped before the first row went in stays so: `--overwrite` CAN LOSE THE FIRST TABLE'S OLD ROWS when
a later step fails. Back the file up first. A write runs the table's triggers.
Through the MCP server database files can be read but are never created or changed.

On Windows only, as csvkit does there, every argument has `~`, `%NAME%`, `$NAME` and `${NAME}` expanded, then is
replaced by the paths it matches as a wildcard (`*`, `?`, `[...]`, `**`); one that matches nothing is kept.
Text in single quotes keeps its `%` and `$`. Elsewhere the shell expands arguments.

Common options (a tool may drop some): `-d`/`--delimiter`, `-t`/`--tabs`, `-q`/`--quotechar`,
`-u`/`--quoting`, `-b`/`--no-doublequote`, `-p`/`--escapechar`, `-z`/`--maxfieldsize`,
`-e`/`--encoding` (default the whole of `PYTHONIOENCODING`, so
`utf-8:replace` or an empty value is an unknown encoding, else `utf-8-sig`; it decodes files and piped standard input, while input given as text, as
through the MCP server, is taken as it is), `-L`/`--locale`, `-S`/`--skipinitialspace`,
`--blanks`, `--null-value`, `--date-format`, `--datetime-format`, `--no-leading-zeroes`,
`-H`/`--no-header-row`, `-K`/`--skip-lines`, `-v`/`--verbose`, `-l`/`--linenumbers`, `--add-bom`, `--zero`,
`-V`/`--version` (`<tool> 2.2.0`), `-h`/`--help`. The tools that infer types (csvjoin, csvjson, csvlook,
csvsort, csvstat, in2csv, csvsql, csvpy) add `-y`/`--snifflimit` and `-I`/`--no-inference`. Column lists take names,
1-based indices (0-based with `--zero`) and ranges (`3-5`). Long options may be abbreviated to a unique prefix.

Exit codes:
- 0: success, `-h`, `-V` and `-n` listings.
- 1: an error ended the run (`<ExceptionType>: <message>` on standard error, a full traceback with `-v`),
  or csvclean found an error.
- 2: an argument error (`usage: <tool> ...` then `<tool>: error: ...`), no tool or an unknown tool.

## snip duplicates (duff 0.5.2)

Report groups of files with identical contents

- Upstream: duff (https://github.com/elmindreda/duff)
- Status: ported

Usage: `snip duplicates [-0HLPaepqrtz] [-d function] [-f format] [-l size] [file ...]`,
`snip duplicates -h`, `snip duplicates -v` - duff's own options, output and exit codes.
Reports clusters of files with identical contents: a header line, then each file name.
With no file operand, file names are read from stdin, one per line (null-terminated with
`-0`). On Windows a line may end in CR LF, and a name must be exact: a dot or space at its
end counts. Delete such a file by its full path after `\\?\`, or Windows deletes the file
whose name lacks the dot or space. Options may be bundled (`-rz`) and take their
argument attached or as the next word. At a terminal, control characters in names are
shown as `\x1B`; a pipe or a file gets the names as they are. On Linux and macOS a name
that is not UTF-8 is listed by its bytes, at the command line only: the .NET API and the MCP
server leave such a file out with a warning, as Windows does with half a surrogate pair.
A given name that holds U+FFFD is left out too: use `-r` on the folder above it.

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

## snip list (eza 0.23.5)

List directory contents with metadata, sorting and tree views

- Upstream: eza (https://github.com/eza-community/eza)
- Status: ported

Usage: `snip list [options] [FILE]...` - eza's own options, output and exit codes. Lists each FILE (a
directory's contents, or a file itself). With no FILE it lists `.` when standard input is a terminal (or, through the
.NET API or MCP server, when no standard input is given), and otherwise reads the paths from standard input,
one per line (`--stdin` forces this; `EZA_STDIN_SEPARATOR`
changes the separator) - so from a script or an agent, always name the paths.

Options that work today:
- Layout: `-1`/`--oneline`, `-l`/`--long`, `-G`/`--grid` (default; when no width is known, one name per
  line, or with `-G` given a grid of 80 columns), `-x`/`--across`, `-w`/`--width COLS`, `-R`/`--recurse`, `-T`/`--tree`, `-L`/`--level DEPTH`, `--follow-symlinks`.
- Display: `-F`/`--classify [WHEN]`, `--absolute [on|off|follow]`, `--color [WHEN]`,
  `--color-scale [all|age|size]`, `--color-scale-mode fixed|gradient`, `--icons [WHEN]`, `--hyperlink [WHEN]`,
  `--no-quotes`, `--short-nix` (a Nix store hash as its first eight characters and `…`), `-X`/`--dereference` (a link
  shown by its target's times and, off Windows, its permissions, owner and size; a broken link by dashes). WHEN is `always`, `auto` or `never`; an optional value takes the next argument, so write `--icons=always`.
- Filtering: `-a`/`--all` (twice adds `.` and `..`), `-A`/`--almost-all`, `-d`/`--treat-dirs-as-files`,
  `-D`/`--only-dirs`, `-f`/`--only-files`, `--show-symlinks`, `--no-symlinks`, `-I`/`--ignore-glob 'GLOB|GLOB'`,
  `--git-ignore` (what git ignores in the repository of a FILE; a tracked file always stays).
- Sorting: `-s`/`--sort name|Name|.name|.Name|size|ext|Ext|date|age|changed|accessed|created|type|none`
  (and `inode`, except on Windows),
  `-r`/`--reverse`, `--group-directories-first`, `--group-directories-last`.
- Long view: `-h`/`--header`, `-i`/`--inode`, `-o`/`--octal-permissions`, `-H`/`--links`, `-b`/`--binary`,
  `-B`/`--bytes`, `-S`/`--blocksize`, `-g`/`--group`, `-n`/`--numeric`, `-t`/`--time FIELD`, `-m`, `-u`,
  `--changed`, `-U`, `--time-style default|iso|long-iso|full-iso|relative|+FORMAT`, `-O`/`--flags`, `-Z`/`--context`,
  `--total-size` (a directory's size is everything in it; no effect on Windows), `--smart-group` (with `-g`, `:` for a
  group named as the user), `-M`/`--mounts` (`[SOURCE (TYPE)]` after what a file system is mounted on; with `-T` too),
  `-@`/`--extended` (each extended attribute below its entry; with `-T` too),
  `--no-permissions`, `--no-filesize`, `--no-user`, `--no-time`, `--no-git`. On Windows the permissions column
  shows file attributes and there is no inode, links, blocks, user or group column, no mount and no extended attribute.
  Elsewhere an `@` after the permissions marks an entry with extended attributes.
- Git, with `-l`: `--git` adds each entry's status in the repository of a FILE, staged then unstaged (`-` none, `N` new, `M`
  modified, `D` deleted, `T` type changed, `U` conflicted, `I` ignored; a directory sums up its files); `--git-repos` adds each
  repository's state (`|` clean, `+` changed) and branch, and `--git-repos-no-status` the branch alone. A column with
  nothing to show is left out.
- Lines of code: `--code[=lines|percent|both]` prints a table by language instead of listing, counting each FILE to the
  bottom but for names starting with `.` and what git ignores; `-l --loc[=lines|percent|both]` adds each file's
  language, code lines and share of the listing's code. Write the mode with `=`.
- `-?`/`--help`, `-v`/`--version`.
Environment: `COLUMNS`, `NO_COLOR`, `LS_COLORS`, `EZA_COLORS`, `EZA_ICONS_AUTO`, `EZA_ICON_SPACING`,
`EZA_MIN_LUMINANCE`, `EZA_OVERRIDE_GIT` (set: as `--no-git`), `EZA_STRICT`, `EZA_STDIN_SEPARATOR` (each `EZA_` variable falls back to `EXA_`).

Example: `snip list -1 --group-directories-first src` prints the directories of `src`, then its files, one per line.

Exit codes: 0 success (an empty listing too); 2 a command-line error (unknown option, invalid value; the
message on stderr), a FILE that does not exist (`"nosuch": <OS message> (os error 2)` on stderr; the other
FILEs are still listed); 3 strict mode (`EZA_STRICT` set) refusing options that do
not combine, `-T` with `-aa`, or an invalid `COLUMNS`, `EZA_GRID_ROWS` or `EZA_ICON_SPACING`.

## snip find (fd 10.5.2)

Find files and directories by name, type, size and time, honouring ignore files

- Upstream: fd (https://github.com/sharkdp/fd)
- Status: ported

Usage: `snip find [options] [pattern] [path]...` - fd's own options, output and exit codes.
The pattern is a regular expression matched against each file name, smart case
(case-insensitive unless a pattern holds an uppercase letter); the options `-s`, `-i`, `-g`, `-F`, `--exact`,
`--and` and `-p` change that. Hidden entries and entries
ignored by `.gitignore`, `.ignore` and `.fdignore` are skipped, and so are those ignored by
the user's own files: in a git repository, git's global excludes file (`core.excludesFile`, else
`~/.config/git/ignore`), and everywhere `fd/ignore` in `APPDATA` on Windows, or in
`XDG_CONFIG_HOME` or `~/.config` elsewhere. Results are printed in ordinal name order, depth first.
With no search path given, results lose their leading `./`, except one that would then start with `-`,
which stays `./-name` so that no program takes it for an option. An empty search path is refused (exit 2).

Options:
- `-H`, `--hidden`: include hidden files and directories.
- `-I`, `--no-ignore`: do not read `.gitignore`, `.ignore`, `.fdignore` or the user's own ignore files.
- `-u`, `--unrestricted`: as `-H -I`; giving it twice changes nothing.
- `--no-ignore-vcs`: do not read git's files: `.gitignore`, `.git/info/exclude` and git's global excludes file.
- `--no-global-ignore-file`: do not read `fd/ignore`. Nothing undoes it.
- `--no-ignore-parent`: do not read ignore files in the directories above a search path.
- `--no-require-git`: apply git's files outside a git repository too.
- `--no-hidden`, `--ignore`, `--ignore-vcs`, `--ignore-parent` and `--require-git` undo `-H`, `-I`, `--no-ignore-vcs`,
  `--no-ignore-parent` and `--no-require-git`; the last one given wins. `--no-hidden` and `--ignore` also take
  their half of `-u` away, wherever they stand: `--ignore -u` is `-H`.
- `-s`, `--case-sensitive`: tell capital letters from small ones. `-i`, `--ignore-case`: never do. The last one given wins.
- `-g`, `--glob`: the pattern is a glob for the whole name, not a regular expression. `*` and `?` match no path separator, `**` does.
- `--regex`: the pattern is a regular expression, the default. Of `-g` and `--regex` the last one given wins; it undoes neither `-F` nor `--exact`.
- `-F`, `--fixed-strings` (alias `--literal`): the pattern is plain text to find anywhere in the name; no character has a meaning of its own.
- `--exact`: the pattern is plain text that must be the whole name. `-g`, `-F` and `--exact` refuse each other (exit 2).
- `--and <pattern>`: a further pattern that must match too, read in the same way; repeatable: `snip find report --and 2026`. The next
  argument is always its value, even `-x`. An uppercase letter in one pattern makes all of them case-sensitive.
- `-p`, `--full-path`: match the patterns against the whole absolute path, with the platform's own separators (`\` on Windows; in a
  glob `/` stands for it too), whatever form of the path is printed. Below a bare drive such as `C:` it is the path as printed,
  `C:sub\a.txt`, unless `-a` is given. `-e` still looks at the file name. Without `-p`, a pattern that holds a `/`, or on Windows a `\`
  and names a directory, is refused with advice (exit 1), for no file name matches it.
- `-e`, `--extension <ext>`: keep only files with this extension; repeatable.
- `-t`, `--type <filetype>`: keep only `f`ile, `d`irectory, `l`ink, e`x`ecutable, `e`mpty,
  `s`ocket, `p`ipe, `b`lock-device or `c`har-device entries; repeatable, and an entry of any type named is kept. `x` and `e` add files (`e` also directories,
  unless one of `f`, `d` and `x` is named) and then keep only what is executable or empty: `-t x -t d` keeps directories the user may enter too.
  `x` asks the system whether the user running snip may execute the entry. On Windows a file must also be named `*.exe`,
  `*.com`, `*.bat` or `*.cmd`, in lower case, or have no extension.
- `-d`, `--max-depth <depth>`: descend at most this many levels.
- `--min-depth <depth>` (alias `--mindepth`): only results at this depth or deeper; an entry right in a search path is at depth 1.
- `--exact-depth <depth>`: only results at exactly this depth. Refused beside `-d` or `--min-depth` (exit 2).
- `--prune`: do not search a directory that is itself a result. Refused beside `-S` or `--exact-depth` (exit 2).
- `-E`, `--exclude <glob>`: leave out what the glob matches, with all below it, whatever ignore files, `-H`, `-I` and `-u` say; repeatable.
  A `.gitignore` glob: without a `/` it matches names at any depth; with one it is matched from the first search path, also for the others.
- `--ignore-file <path>`: one more ignore file in `.gitignore` format, also with `-I`; repeatable. It ranks below every other
  ignore file, a later one above an earlier one, and its patterns start from the working directory. A file that cannot be read is
  reported on standard error and the search goes on. A named pipe is read once, to its end, and without a writer it is waited for,
  as fd does; the MCP server ends such a call after 30 seconds.
- `--ignore-contain <name>`: leave out every directory that holds an entry of this name, a search path too; repeatable.
- `-L`, `--follow` (alias `--dereference`): follow symbolic links: go into linked directories and
  judge every link by its target, so `-t l` keeps only links whose target is missing. Those are
  always listed, even when ignored or hidden. `--no-follow` undoes it; the last one given wins.
- `--one-file-system` (aliases `--mount`, `--xdev`): do not go into directories on another file
  system than their search path's; they are still listed.
- `--show-errors`: report on standard error each path that could not be read, as
  `[fd error]: <path>: <reason> (os error <number>)`, and each link that leads back to a directory
  it is inside of. Without it they are passed over in silence. The exit code is the same either way.
- `-S`, `--size <size>`: keep only files of this size - `+` (at least), `-` (at most) or neither (exactly), a whole
  number and a unit, in either case: `b`; `k`, `m`, `g`, `t` (powers of 1000); `ki`, `mi`, `gi`, `ti` (powers of 1024).
  The unit is required: `+10k`, `--size=-1mi`, `0b`. Repeatable, and an entry must meet every one: `-S +1k --size=-1m`. The size is the
  file's length, not the disk space it takes. Directories, pipes, sockets and devices are never kept. A link to a file is
  judged by its own length (0 on Windows, else that of the path it holds), and with `-L` by its target's.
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
- `-a`, `--absolute-path`: print absolute paths. `--relative-path` (not in fd's help) undoes it; the last one given wins.
- `-C`, `--base-directory <path>`: search from this folder, as if snip had been started in it: search paths, `--ignore-file`
  and results are relative to it, and `-x`/`-X` commands start in it, so `-x ./tool` is that folder's. The last one given
  wins. A path that is no directory stops the search (exit 1). On Linux and macOS a link to it is followed first, and
  `-x`/`-X` are refused when the folder's path is not UTF-8.
- `--search-path <path>`: a search path given as an option, instead of after the pattern; repeatable. With it the pattern
  may be left out. Refused beside a positional path (exit 2).
- `-c`, `--color <when>`: `auto` (the default: colour when standard output is a terminal and
  `NO_COLOR` is not set or empty), `always` or `never`. Colours come from `LS_COLORS`, else fd's own
  defaults; directories, extensions, links, links to nothing and (on Linux and macOS) modes, pipes,
  sockets and devices are coloured as fd does. At a terminal, control characters in names are shown as `\x1B`.
- `-q`, `--quiet` (alias `--has-results`): print nothing; exit 0 when something matches, else 1. The search ends at the first
  match. Refused beside `--max-results` (exit 2).
- `--max-results <count>`: end the search after this many results; 0 is no limit. `-1` is `--max-results 1`; of the two
  the last one given wins. The results kept are the first in name order.
- `-q`, `-1` and `--max-results` each refuse `-x` and `-X` (exit 2), and beside one of them `--batch-size` does nothing.
- `--max-buffer-time <milliseconds>` (not in fd's help): checked and ignored, for results are printed as they are found.
- `-0`, `--print0`: end each result with NUL instead of a newline. Paths then keep their leading `./`.
- `--format <fmt>`: print each result through this template instead, with the placeholders of `-x`; `{{` and `}}`
  are braces, and other text is printed as it is (`\n` too). Names are never read as templates. The output is
  never coloured, and a directory gets no trailing separator. Every template is valid, and one that starts
  with `-` is taken too. With `-x` or `-X` it does nothing.
- `--path-separator <separator>`: write this in place of `\` on Windows and `/` elsewhere. In what `--format`, `-x`
  and `-X` put in for a placeholder it replaces every separator, `/` on Windows too. On Windows it can be one byte at most,
  else exit 1, and it is `/` by default when `MSYSTEM` is set and not empty, as in Git Bash.
- `--strip-cwd-prefix[=auto|always|never]`: whether paths lose their leading `./` when no search path is given: `always` (also
  without a value), `never` or `auto` (the default: unless `-0`, `-x` or `-X` is given). A path that would then
  start with `-` keeps it. Refused beside a search path (exit 2).
- `-j`, `--threads <num>`: how many `-x` commands run at once (at least 1; default the number
  of logical CPUs); the search itself runs on one thread, so results come in name order.
- `-x`, `--exec <cmd> [args]... [;]`: run the command once per result instead of printing it;
  the command ends at `;` or the end of the line. Placeholders: `{}` the path, `{/}` its
  file name, `{//}` its parent, `{.}` the path without extension, `{/.}` the file name
  without extension; with none, the path is appended. With no search
  path given, paths start `./` (see `--strip-cwd-prefix`), but `{/}`, `{.}` and `{/.}` do not: put `--` before them if a name can start
  with `-`. With more than one thread each command's output is written whole when it ends.
  Repeatable: the commands run in order for each result, stopping at the first that fails.
- `-X`, `--exec-batch <cmd> [args]... [;]`: run the command once with every result as
  arguments (one placeholder at most, never the program itself, else exit 2); a long list
  is split to keep within the platform's command-line limit. Refused beside `-x` (exit 2).
- `--batch-size <size>`: the most results per `-X` run; 0 (the default) for no limit.
- `-l`, `--list-details`: list the results with `ls -l -h -d` instead of printing them, coloured as `--color` says (`gls` if it is
  there on macOS, else its own `ls`). On Windows GNU `ls` must be installed, else exit 1. `ls` is only
  taken from a directory `PATH` gives in full (or Windows' own), never from the current or the searched one. A long list is split
  as for `-X`, and `--batch-size` applies. Refused beside `-a`, `-0`, `--format`, `-x`, `-X`, `-q`, `-1` and `--max-results`
  (exit 2). The MCP server does not run it.
- `--hyperlink[=auto|always|never]` (alias `--hyper`): link each printed result to its `file://` address (the terminal's OSC 8
  sequence); `auto`, which a bare `--hyperlink` means, links only coloured output; `never` is the default. The address holds the
  host name on Linux and macOS, and every byte of the path but ASCII letters, digits and `/:-._~` percent-encoded. It does nothing
  with `-x`, `-X` or `-l`.
- `-h`: print fd's summary of its options; `--help`: print fd's full help; `-V`, `--version`: print
  `fd 10.5.2`. Exit code 0, and nothing is searched or run. The first of them on the command line
  wins and nothing after it is read; an invalid option before it is an error (exit 2). The help wraps
  at the terminal's width, else at `COLUMNS`, and never wider than 98 columns. It is fd's own text, so it
  also describes the options below.

Not yet ported, and not in fd's help: `--gen-completions`, refused with exit code 2 and "not yet ported from fd".

Exit codes:
- 0: the search ran, whether or not anything matched (but see `-q`).
- 1: with `-q`, nothing matched; or an error stopped it: an invalid pattern, one that can match no name (one with a `/` and no `-p`; on Linux and macOS also
  one that only matches a leading dot, as `^\.git`, without `-H`), a time value that is not a valid date or duration,
  a path separator fd refuses, or no search path is a directory; or a `-x`/`-X` command failed, exited non-zero or was not found; or the program
  reading the output (as `head -1`) went before the end.
- 2: the command line is not valid, or names an option not yet ported.

Example: `snip find -e cs` lists every C# file below the working directory.

## snip fuzzy (fzf 0.76.0)

Rank lines by fuzzy match against a query

- Upstream: fzf (https://github.com/junegunn/fzf)
- Status: ported

Usage: `COMMAND | snip fuzzy [options]` or `snip fuzzy [options]` - fzf's own options, output and exit codes.
**Scripts and agents: use `-f`/`--filter QUERY`**, e.g. `printf 'a\nb\n' | snip fuzzy -f a`: it reads candidates from
standard input, prints the matching lines best first and exits, with no terminal.
Without `-f` it is fzf's interactive finder: a person types a query on the terminal and picks; Enter prints the
selection, Esc or Ctrl-C aborts. Candidates come from standard input when it is not a terminal, else from the shell
command in `FZF_DEFAULT_COMMAND`, else from walking the current directory (`--walker`, `--walker-root`, `--walker-skip`).
Without a terminal (the .NET API and the MCP server never have one) it prints fzf's error and exits 2, unless
`-1`/`--select-1` or `-0`/`--exit-0` settles the outcome first. Options are read from
`FZF_DEFAULT_OPTS_FILE` and `FZF_DEFAULT_OPTS` before the command line.
With `-f` candidates come from the same places. The .NET API and the MCP server take a left-out standard input as a
terminal, so there `-f` matches the files of the working folder; an empty text is empty piped input and matches nothing.
`--bind 'start:reload:COMMAND'` reads the output of a shell command in
place of all of them; under `-f` placeholders such as `{q}` in it are not replaced.

Query syntax (extended search): space-separated terms must all match; `|` between terms means OR;
`'term` exact, `^term` prefix, `term$` suffix, `!term` inverse. Smart case: a query with an
uppercase letter is case-sensitive.

Options that change the output:
- `-f`, `--filter <query>`: filter mode, no terminal needed.
- `-e`, `--exact`: exact rather than fuzzy terms. `+x`, `--no-extended`: no query syntax.
- `-i`, `--ignore-case`; `+i`, `--no-ignore-case`; `--smart-case` (default).
- `--literal`: do not normalize latin letters with accents.
- `--scheme <default|path|history>`: scoring scheme; also resets the tiebreak.
- `--algo <v1|v2>`: fuzzy matching algorithm; `v2` (default) finds the best match, `v1` the first.
- `-n`, `--nth <ranges>`: match only these fields. `--with-nth <ranges>`: show only these fields.
  `--accept-nth <ranges>`: print only these fields. `-d`, `--delimiter <str>`: field delimiter
  (default: AWK-style whitespace). `--with-nth` and `--accept-nth` also take a template such as
  `{n}: {1} - {3..}`: `{1}` is a field without its delimiter, `{n}` the line's position from 0.
- `+s`, `--no-sort`: keep input order; under `-f` without `--tac` or `--sync`, each match is printed as soon as its line has been read, so an input that never ends works.
  `--tiebreak <length|chunk|pathname|begin|end|index>`, or several of these with commas between them.
- `--tac`: reverse input order. `--tail <n>`: keep only the last n input lines (ignored by `-f --no-sort` without `--tac` or `--sync`).
- `--header-lines <n>`: the first n lines are a header, not candidates.
- `--read0` / `--print0`: NUL-separated input / output. `--print-query`: print the query first.
- `--ansi`: strip ANSI colour codes before matching.
- `--bench <duration>` (such as `500ms` or `3s`), with `-f`: reads all candidates, searches them again and again for that long and
  prints one line of timings in place of the matches, exit 0. There is no upper limit: it runs as long as asked unless cancelled.
- `--threads <n>`: the most threads that match under `-f`, never more than the processors; the matches are the same. Without it, one.
- `--version`, `--help`, `--man`: fzf's version line, help text and manual page source (roff,
  starting `.ig`; snip never pipes it to `man`); the last of these wins.
- `--bash`, `--zsh`, `--fish`, `--nushell`: print fzf's key bindings and completion script for that
  shell, byte for byte as fzf 0.76.0 prints it (the script calls `fzf`, not `snip fuzzy`), exit 0.
  They join the last-wins rule of `--version`/`--help`/`--man`, and win over `-f`.
Interactive options (`--height`, `--layout`, `--bind`, `--preview`, `-m`/`--multi`, `-q`/`--query`, `--history`,
`--expect`, `--color` and the rest) work as in fzf; `--ambidouble` (`--no-ambidouble`) draws characters of ambiguous width two columns wide, and `--tty-default <device>` or
`--no-tty-default` choose the finder's terminal on Linux and macOS; under `-f` interactive options are checked and ignored, except `start:reload`, `--with-shell`, `--walker`, `--walker-root` and `--walker-skip`.
Not supported: `--listen` and `--listen-unsafe` exit 2 in the interactive finder, because snip never opens a network port.
On Linux and macOS, inside tmux or Zellij (`TMUX` or `ZELLIJ` set), `--tmux`/`--popup` given after any `--height` open the
finder in a popup: `snip` runs `tmux` or `zellij` and itself again inside it. A tmux popup is used where fzf opens a
floating pane (tmux 3.7 or above), and in a popup `change-border-label` and `toggle-zoom` leave the native border as it is.
On Windows the finder draws in the current terminal.

Exit codes: 0 at least one match, 1 no match, 2 an error (the message on stderr, no prefix),
130 the finder was aborted; `become` gives its command's exit code.

## snip disk (gdu 6.0.0)

Analyse disk usage by directory

- Upstream: gdu (https://github.com/dundee/gdu)
- Status: ported

Usage: `snip disk [options] [directory]...` - gdu's own options, output and exit codes. When
standard output is a terminal it shows gdu's terminal UI, which waits for keys: scripts and agents
should pass `-n`. With no directory the working directory is scanned. Otherwise a listing shows the
directory's direct children, largest first: a size column, then the name (`/` before a directory's).
Several directories are listed together by their absolute paths. Options also come from gdu's config file
(`--config-file`, else `.gdu.yaml` in the home directory, and `/etc/gdu.yaml` off Windows);
flags override it.

Options:
- `-n`, `--non-interactive`; `-p`, `--no-progress`: run without the terminal UI.
- `-a`, `--show-apparent-size`: apparent sizes instead of disk usage.
- `-s`, `--summarize`: only the total. `-t`, `--top <n>`: the n largest files, by absolute path.
- `--depth <n>`: every item to depth n, by absolute path. `--reverse-sort`: the order turned round, so smallest first by default.
- The config file's `sorting:` orders a listing and each level of `--depth`, not `--top`: `by` is `size`, `name`, `itemCount`
  or `mtime` (anything else is `size`), and `order` is `asc`, or descending for anything else.
- `-C`, `--show-item-count`: an item count column. `--si`: decimal prefixes (kB);
  `--no-prefix`: raw byte counts; `-k`, `--show-in-kib`: every size in KiB (kB with `--si`).
  `--show-symlink-target`: a listed symbolic link as `name -> target`.
- Environment, read when none of `--si`, `--no-prefix` or `-k` is given: `BLOCK_SIZE` (else
  `BLOCKSIZE`) counts sizes in blocks, rounded up: `1000` or `2k` prints bare counts, a unit
  alone (`k`, `KiB`, `kB` ... `E`, `EB`) prints counts with that unit (`6kB`); `si` turns on
  decimal prefixes; `human-readable` or a value gdu cannot read changes nothing.
- At a terminal a listing and the `-d` table are coloured, in wider columns; `-c`, `--no-color` (or `no-color: true` in the
  config file) prints the form a pipe gets. `NO_COLOR` set to anything but nothing, or `TERM=dumb`, takes away the
  colours and keeps the wide columns. As in gdu, names are written unchanged, control
  characters included.
- At a terminal without `-p` a line shows how far a scan has come, or that an export is being read or written, and is blanked
  before the listing or an error; `-u` gives its spinner ASCII characters. A pipe, a file, `-o -` and a listing from `-r` never
  get it.
- Filters: `-i`, `--ignore-dirs <paths>`; `-I`, `--ignore-dirs-pattern <regexes>`;
  `-X`, `--ignore-from <file>`; `-G`, `--ignore-from-gitignore <file>`; `-H`, `--no-hidden`;
  `-T`, `--type <exts>`; `-E`, `--exclude-type <exts>`; `--min-size <bytes>`;
  `--since`/`--until <RFC3339|YYYY-MM-DD>`; `--max-age`/`--min-age <duration>` (`7d`, `2h30m`).
- `-x`, `--no-cross`: stay on one file system. `-L`, `--follow-symlinks`: count a linked file's
  size, and report a broken link on stderr; a link given as the path is always followed.
  `--sequential`, `-m`, `--max-cores <n>`: how the scan runs.
- `-A`, `--show-annexed-size`: with `-L`, a broken link to a git-annex file counts the size in its key, its apparent
  size (its disk usage too on Windows), instead of being reported. Without `-L` it changes nothing, as in gdu.
- `--exclusive-size`: disk usage counts only the bytes a file shares with no other (reflinks, APFS clones), which
  deleting it frees; `-o` adds the shared bytes as `shsize`. A file that cannot be measured keeps its usage. Linux and
  macOS only: ignored on Windows, as in gdu.
- `--archive-browsing`: zip, jar and tar files (plain, or compressed with gzip, bzip2 or xz: tar.gz, tgz, tar.bz2, tbz2,
  tar.xz, txz) are read as directories, their entries at their uncompressed sizes; an archive that cannot be read,
  or an xz file asking for a dictionary over 64 MiB, stays a file, and each counts as the file it is in the
  totals. As in gdu, a plain listing shows no archive's contents: add `--depth`, `-t`, `-o`, `--db` or
  `--sequential`. In the terminal UI archives open like directories; `d`, `e`, `b`, `v` and `o` refuse what is in one, and
  on the archive itself `d` deletes the file and `e` is refused.
- `-o`, `--output-file <file|->`: write gdu's JSON export instead of a listing
  (`--output-attrs <list>` picks its attributes); `-f`, `--input-file <file|->`: list an export.
  `-s` exports the directory alone with its totals, else `-t <n>` the n largest files by apparent size
  under their directories, which then total only those files, else `--depth <n>` the tree to depth n.
- `-D`, `--db <path>`: also store the scan in a database, replacing the one there: a BadgerDB directory for a
  name ending in `.badger`, else an SQLite file; gdu reads either. What gdu did not make is refused. `-r`, `--read-from-storage`: list the scan of that same directory from `--db` without
  scanning; it works with every listing option and with `-o`. In the terminal UI, deleting, emptying and
  `r` update the database; a listing from `-r` deletes only what is still as it was stored, until `r`.
- `-d`, `--show-disks`: instead of a listing, the mounted disks of Linux and macOS as a table (Device, Size,
  Used, Free, Used%, Mount point); directories given are not scanned. On Windows it is gdu's error, exit 1. A
  network mount that does not answer holds it up, as it does gdu. In the terminal UI the disks are a screen of their
  own: Enter or right scans the chosen one, without the other file systems mounted below it, and left at the top of
  that scan comes back to the disks. As in gdu, in such a scan only right opens a directory, not Enter.
- `--write-config`: first write the options given that differ from the defaults, with the settings the config file
  already holds, to the last `--config-file`, else the default one, then list as usual. Comments and unknown settings in
  that file are lost, and `--log-file` is saved too.
- `-l`, `--log-file <file|->`: log the options, the resolved settings, the directories scanned and what was ignored
  or could not be read, replacing the file; `-` is standard output. Not logged, though gdu does: archives read,
  git-annex keys, the database and the terminal UI's actions.
- `-h`, `--help`; `-v`, `--version`; `snip disk help [command]`;
  `snip disk completion bash|zsh|fish|powershell [--no-descriptions]`: gdu's completion scripts.
  They complete the command name `gdu`, and are answered by `snip disk __complete` (`__completeNoDesc`
  without descriptions).
- Accepted with no effect on the listing, as in gdu: the terminal UI's options.

Terminal UI (standard output is a terminal and none of `-n`, `-p`, `-s`, `-t`, `-o` or `--no-prefix` is
given, or `--interactive`):
- Keys, as its `?` help lists them:
  - `up/down, k/j`: Move cursor up/down
  - `pgup/pgdn, g/G`: Move cursor top/bottom
  - `enter, right, l`: Go to directory/device
  - `left, h`: Go to parent directory
  - `r`: Rescan current directory
  - `E`: Export analysis data to file as JSON
  - `/`: Search items by name
  - `T`: Filter items by file type (extension)
  - `a`: Toggle between showing disk usage and apparent size
  - `B`: Toggle bar alignment to biggest file or directory
  - `c`: Show/hide item count
  - `m`: Show/hide latest mtime
  - `b`: Spawn shell in current directory
  - `q`: Quit gdu (asks to confirm after a long scan)
  - `Q`: Quit gdu and print current directory path
  - `tab`: Preview results found so far
  - `esc`: Stop scanning and keep results
  - `d`: Delete file or directory
  - `e`: Empty file or directory
  - `D`: Move file or directory to trash
  - `space`: Mark file or directory for deletion
  - `p`: Print marked items paths to stdout after quitting
  - `y`: Copy path of file or directory to clipboard
  - `I`: Ignore file or directory
  - `v`: Show content of file
  - `o`: Open file or directory in external program
  - `i`: Show info about item
  - `n`: Sort by name (asc/desc)
  - `s`: Sort by size (asc/desc)
  - `C`: Sort by item count (asc/desc)
  - `M`: Sort by mtime (asc/desc)
- `D` moves to the trash as gdu does: with `--trash-command <command>` (off Windows), `/bin/sh` runs it with the
  item's path as `$1` and `GDU_TRASH_PATH`, the path appended unless the command names it; else into the FreeDesktop
  trash (`$XDG_DATA_HOME/Trash`, else `~/.local/share/Trash`), on macOS through `/usr/bin/trash`. On Windows it only
  says that moving to the trash is not supported. `--no-delete` turns it off.
- `--mouse` (config `mouse`): a click selects a row, a double click opens the selected item and the wheel moves
  the selection. The mouse does nothing over a dialog or another page, so no click deletes or confirms anything.
- Tab during a scan lists what was found when it was pressed (the files of the directory scanned and its
  finished directories): the keys move, sort, toggle columns and show the help there, none deletes, writes or starts
  anything, and Tab, Esc or left at its top go back to the progress. It does nothing once only the totals, the
  archives or the shared usage are left to work out. `-f` shows `Reading...` while the export is read.
- Ctrl+Z suspends it, except on Windows. The shell is `--shell`, else `SHELL` (`COMSPEC` on Windows): a name in
  `PATH` or an absolute path. On Windows `o` runs a program or script, as opening it in Explorer does.
- Options: `-a`, `-B`, `-C`, `-M` start with those columns; `-c` no colours; `-u` ASCII bars; `--si`;
  `--show-symlink-target`; `--no-confirm-quit`; `--ctrl-c-quits`; `--shell <program>`;
  `--no-spawn-shell` turns `b` and `o` off; `-f` browses an export; the config file's `change-cwd` moves the
  process to each directory listed, and it is moved back when the UI ends.
- `--collapse-path` lists a chain of directories that each hold only the next one as one row (`/a/b/c`), which
  opens, marks and deletes its last directory. The config file's `browse-parent-dirs` lets `h` or left at the
  top scan the directory above and list it.
- The config file's `style:` (colours, `header`'s `hidden`, `use-old-size-bar`, `show-bar-percentage`,
  `show-item-count-bar`) and `sorting:` (`by`: `size`, `name`, `itemCount`, `mtime`; `order`: `asc`, `desc`)
  change it. A colour is a W3C name in lower case or `#rrggbb`.

Not supported, by design (exit 2, "not supported, by design"), because Snip never touches the
network: `--web`, `--enable-profiling` and `--self-update`.

Exit codes:
- 0: the listing, export, help or version was printed; directories that could not be read are
  reported on standard error (`gdu: cannot read directory ...`) and skipped.
- 1: an error, printed as one `Error: ...` line on standard error: an unknown or malformed
  option, a root that does not exist or is nested in another, contradicting options, a bad
  pattern, time value, export file, JSON input or `--db` database.
- 2: an option refused for good.

Example: `snip disk -np .` lists the working directory's entries by size.

## snip json (jq 1.8.2)

Query and transform JSON with the jq language

- Upstream: jq (https://github.com/jqlang/jq)
- Status: ported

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

- `snip json --run-tests [--skip 1] [--take 1] [<file>]...`: jq's test runner, over test files
  or standard input: blocks of a program, its input and its expected outputs, or `%%FAIL`, a
  program and its compile error. Exit 0 when all pass, 1 when one fails or a file cannot be
  opened, 2 when the skip passes the end. Only `-L` and `-b` before it change anything; arguments after it are
  the runner's. The closing `Test jq...` headings are jq's; no test of Snip runs under them.

Not yet ported (exit 2, "not yet ported from jq"): `--debug-dump-disasm` and `--debug-trace`.

Exit codes:
- 0: success; with `-e`, the last output was neither `false` nor `null`.
- 1: with `-e`, the last output was `false` or `null`.
- 2: a usage error, or an input file, `-f` file or argument file could not be opened;
  on Windows also when the program reading the output (as `head -1`) went before the end.
- 3: the program does not compile (`jq: error: ...`, `jq: 1 compile error`).
- 4: with `-e`, there was no output.
- 5: a runtime error (`jq: error (at <stdin>:0): ...`), an input parse error, or `halt_error`.
- n: `halt_error(n)`; for a negative n, 0, or with `-e` its absolute value.
- 134, on Windows -1073740791: the program recursed too deep (`jq: error: cannot allocate memory`).
- 141: on Linux and macOS, the program reading the output went before the end.

## snip data (Miller 6.24.0)

Transform records in CSV, TSV, JSON and other formats

- Upstream: Miller (https://github.com/johnkerl/miller)
- Status: ported

Usage: `snip data [main flags] <verb> [verb flags] [then <verb> [verb flags] ...] [file]...` - mlr's own
command line, output bytes and exit codes. With no file it reads standard input; `-n` reads none.
A verb is required: a file name where the verb belongs is reported as an unknown verb. Verbs chain
with `then`; main flags may also follow the chain after `--`. Output lines end in LF on every
platform, as mlr's do.

Main flags:
- Formats: `--icsv --itsv --ijson --ijsonl --idkvp --inidx --ixtab --ipprint --imd --ibox --idcf --irecutils` (input),
  `--ocsv --otsv --ojson --ojsonl --odkvp --onidx --oxtab --opprint --omd --obox --odcf --orecutils` (output), `--csv`,
  `--tsv`, `--json`, `--box`, `--dkvpx`, `--dcf`, `--recutils`, `-i <format>`, `-o <format>`, `--io <format>`, and savers of two letters (`--c2j`, `--c2p`,
  `--t2j`, `--j2c`, ...; `u` is box: `--c2u`, `--u2j`). Default DKVP in and out.
- Format names for `-i`: `box`, `csv`, `csvlite`, `dcf`, `dkvp`, `dkvpx`, `gen`, `json`, `markdown`, `md`, `nidx`, `pprint`, `recutils`, `tsv`, `xtab`, `yaml`; for `-o`: `box`, `csv`, `csvlite`, `dcf`, `dkvp`, `dkvpx`, `json`, `jsonl`, `markdown`, `md`, `nidx`, `pprint`, `recutils`, `tsv`, `xtab`, `yaml`.
- Recutils input: a name repeated in a record becomes `name_2`, or with `--recutils-arrays` one array.
- USV and ASV: `--iusv`, `--iasv` (input), `--ousv`, `--oasv` (output), `--usv`, `--asv` (both). Flags only: `-i`, `-o` and
  `--io` take neither name. `--iusvlite`, `--asvlite` and the rest with `lite` at the end mean the same.
- Separators: `--fs --ifs --ofs --ps --ips --ops --rs --irs --ors` (names such as `comma`,
  `semicolon`, `tab`, `space`), `--ifs-regex`, `--ips-regex`, `--repifs`.
- CSV/TSV: `--implicit-csv-header`/`--hi`, `--headerless-csv-output`/`--ho`, `-N`,
  `--allow-ragged-csv-input`, `--lazy-quotes`, `--csv-trim-leading-space`, `--quote-all`.
- JSON: `--jvstack`, `--no-jvstack`, `--jlistwrap`, `--no-jlistwrap`, `--jvquoteall`.
- PPRINT, XTAB, Markdown: `--barred`, `--barred-unicode`, `--barred-input`, `--right`,
  `--right-align-numeric`, `--xvright`, `--md-aligned`.
- Fixed-width PPRINT input, whose names and values may hold spaces: `--fw`, or `--fixed spec` (`widths:4,5`,
  `left-align`, `left-align-multi-word` (what `--fw` means), `right-align`, `right-align-multi-word`).
- Flatten: `--flatsep`, `--no-auto-flatten`, `--no-auto-unflatten`.
- Compressed input: `--gzin`, `--zin`, `--bz2in` and `--zstdin`, for every file, standard input and `join`'s left file; without a flag a
  file whose name ends in `.gz`, `.z`, `.bz2` or `.zst` is decompressed. A zstd frame with a window over 512 MiB or one that
  needs a dictionary is refused.
  `file://path` reads `path`; `http://` and `https://` are refused, exit 2, since Snip never touches the network.
- Input through a command: `--prepipe cmd` gives each file (or standard input, or `join`'s left file) to `cmd` as its standard
  input and reads what it writes; `--prepipex cmd` puts the file's name after `cmd`, quoted. Also `--prepipe-gunzip`,
  `--prepipe-zcat`, `--prepipe-zstdcat`, `--prepipe-bz2`. The command runs through `/bin/sh -c`, or `%COMSPEC% /c` on Windows
  (`sh -c` inside MSYS2). Its exit code is ignored. Once `head` is done a command is
  read for 10 seconds at most, then stopped. Under `cmd.exe`, `--prepipex` refuses a name that holds any of `%!&|<>^"`, exit 1.
- Comments: `--pass-comments`, `--skip-comments`, `--pass-comments-with x`, `--skip-comments-with x`.
- Other: `-n`, `--from file`, `--mfrom files --`, `--files file`, `-s file`, `--norc`, `--profile name`,
  `--tz`, `--seed`, `-S`, `-A`, `-O`, `--no-dedupe-field-names`, `--records-per-batch`.
- Time zones: `--tz`, `TZ` and the DSL take IANA names such as `Asia/Tokyo` on Linux and macOS; on Windows only `UTC`
  is known, as in mlr.exe, unless `ZONEINFO` or `GOROOT` names a time-zone database (not in an MCP call). A `TZ` that
  names no zone is an error (exit 1).
- `.mlrrc`: `MLRRC` (or `$HOME/.mlrrc`, then `./.mlrrc`) is read as mlr reads it; `MLRRC=__none__`
  reads none.
- `--ofmt fmt` (`--ofmte n`, `--ofmtf n`, `--ofmtg n` for `%.ne`, `%.nf`, `%.ng`), or `MLR_OFMT` without it, formats every float, those
  read unchanged from the input too, wherever it becomes text: `--ofmt %.3f`. Ints and strings stay. In JSON a float whose text
  would not be a number is written unformatted, and so is every float in YAML. The format, a width and a precision are at most 1100.
- Colour: at a terminal names are bold and underlined, and the output elsewhere is plain. `-C` (`--always-color`) colours everywhere, files
  written by `tee`, `split`, redirects and `-I` and maps turned into text included; `-M` (`--no-color`) nowhere; the last one counts, also
  among a verb's flags. Without either, `NO_COLOR` or `MLR_NO_COLOR` is as `-M`, else `MLR_ALWAYS_COLOR` as `-C` (not in the .NET API and
  the MCP server). `--key-color`, `--value-color` and `--help-color`, or `MLR_KEY_COLOR`, `MLR_VALUE_COLOR` and `MLR_HELP_COLOR`, take
  names and codes joined by `-`: `red`, `bold-170`, `plain`. NIDX and YAML are never coloured. For output another program reads, leave `-C` out.
- `--no-shell`, or `MLR_NO_SHELL` set to `1`, `true` or `yes`, starts no program for the whole run: `system` and
  `exec` give `(error)`, and `| command`, `tee -p` and `--prepipe` end with exit 1. The DSL cannot undo it.
- `-x`, or `MLR_FAIL_ON_DATA_ERROR` set, before the verb: ends with exit 1 at the first record with a field that holds an error, instead of
  writing `(error)`, and names its place and field, and for most functions the reason. Not for `tee`, `split` and redirects.
- Information: `--version`, `--bare-version`, `-h`/`--help`, `snip data help`, `snip data version`,
  `snip data <verb> --help`, `--list-color-names`, `--list-color-codes`. Lists: `-l` (verbs), `-f` (DSL
  functions), `-k` (DSL keywords). Usages of all: `-L`, `-F`, `-K`, and `-g` (main flags), which stops with
  exit 2 at the first flag not yet ported.
- `snip data help <topic>`: `topics` (Miller's whole list), `verb <name>...`, `function <name>...`,
  `keyword <name>...`, `flag <name>...` (with its dashes), `list-function-classes`, `list-functions-in-class <class>...`,
  `usage-functions-by-class`, `basic-examples`, `file-formats`, `mlrrc`, `type-arithmetic-info`,
  `type-arithmetic-info-extended`, `list-separator-aliases`, `list-separator-regex-aliases`, `flags` (as `-g`) and its
  sections (`csv/tsv-only-flags`, `separator-flags`, ...; `topics` names them), which stop as `-g` does.
- `snip data help <name>...` prints the help of every main flag (with its dashes), verb, function and keyword of exactly that name;
  `snip data help find <text>...` of each with the text in its name, not in its description. Both mind upper and lower case, and stop
  with exit 2 at a main flag not yet ported. A name not found is a message on standard output, exit 0. After flags alone, `find` also says
  "No help found", as mlr does.
- Wildcards on Windows: outside MSYS2 and Git Bash (`MSYSTEM` unset) snip itself, as mlr.exe, turns every argument that is a pattern of `*`, `?` or
  `[a-z]` into the names it matches, quoted or not, and an expression or separator too. Letter case counts, hidden files match, and a pattern without a match stays.
  `'...'` holds one argument also in `cmd.exe`. Not in the .NET API and the MCP server, where a pattern is a file name.
- In place: `-I` replaces each named file with the output of its own run (`NR`, `FILENUM` and `@` variables start anew), print text and passed
  comments included; standard output gets only `put -v` trees and what `tee`, `emit` or `fmtnum` sends there. A run that fails keeps its
  file as it was and stops, exit 1; files before it stay rewritten. `.gz` and `.z` files are compressed again. Refused: no file, `-n`, `--prepipe`,
  `.bz2`, `.zst`, `file://`, folders, JSON that is not UTF-8, and a verb that writes the file itself. A link is replaced by a file.
- `--nr-progress-mod <n>` writes `NR=... FNR=... FILENAME=...` to standard error for every nth record read, none for `seqgen` or `-n`.
  `--time` ends a run that succeeded with a standard error line: the seconds, then the command line.
- `--load <file>`, `--mload <file>... --` and `--no-auto-unsparsify` are accepted and do nothing, as in mlr: no file is read.
- `--errors-json`, or `MLR_ERRORS_JSON` set to `1`, `true` or `yes`, writes a command-line error to standard error as a JSON object:
  `error`, `kind` (`unknown-verb`, `unknown-flag`, `verb-option-error`, `dsl-parse-error` or `generic`), and where they apply
  `token`, `verb`, `hint` and `did_you_mean`. A verb's usage and `cannot parse DSL expression.` still come first as text.
  Errors while records are read stay text.
- `snip data help ... --as-json`, or `MLR_HELP_JSON` set to `1`, `true` or `yes`, prints JSON, as mlr does: with no topic
  the whole catalogue of verbs, functions, flags and keywords (about 300 KB); `verb`, `function`, `flag` or `keyword`
  with names gives those entries (`[]` for unknown ones); `snip data help --as-json --index` gives name and summary
  of everything; another topic exits 1. The catalogue is mlr's, so it also lists what is not yet ported.
- Not yet ported (exit 2, "not yet ported from Miller"): `snip data help auxents` and `snip data help terminals`.

Verbs ported: altkv, bar, bootstrap, bootstrap-ci, case, cat, check, clean-whitespace, count-distinct, count, count-similar, cut, decimate, describe, fill-down, fill-empty, filter, flatten, format-values, fraction, gap, grep, group-by, group-like, gsub, having-fields, head, histogram, json-parse, json-stringify, join, label, latin1-to-utf8, least-frequent, merge-fields, most-frequent, nest, nothing, put, rank, regularize, remove-empty-columns, rename, reorder, repeat, reshape, sample, sec2gmtdate, sec2gmt, seqgen, shuffle, skip-trivial-records, sort, sort-within-records, sparkline, sparsify, split, ssub, stats1, stats2, step, sub, summary, surv, tac, tail, tee, template, top, utf8-to-latin1, unflatten, uniq, unspace, unsparsify.

`put` and `filter` run Miller's DSL, with `-f`, `-e`, `-s`, `-q`, `-x`, `-v`, `-S`, `-w`, `-z` and redirects
`> >> |` to files and commands.

Examples:
- `snip data --icsv --ojson cat in.csv`
- `snip data --icsv --opprint head -n 1 then put '$c=$a+$b' in.csv`
- `snip data --c2p sort -nr x then head -n 3 in.csv`
- `snip data -I --csv sort -f a one.csv two.csv` (rewrites both files)

Exit codes:
- 0: success (also no records out, help and version).
- 1: every error mlr reports, as `mlr: ...` or `mlr <verb>: ...` on standard error: an unknown flag
  or verb, a bad flag value, a DSL parse or runtime error, an input that cannot be opened (the
  operating system's text) or is malformed; on Windows also when the program reading the output
  (as `head -1`) of records went before the end; for help that is 0.
- 2: a part of Miller not yet ported; or where mlr itself panics (`head -n` with no value).
- 141: on Linux and macOS, the program reading the output went before the end.

## snip search (ripgrep 16.0.0)

Search file contents recursively for a pattern, honouring ignore files

- Upstream: ripgrep (https://github.com/BurntSushi/ripgrep)
- Status: ported

Usage: `snip search [options] <pattern> [path]...` - rg's own options, output and exit codes.
The pattern is a regular expression in the Rust regex crate's syntax, matched line by line
unless `-U` is given, case-sensitive. Without a path it searches standard input when that is a file or pipe that is
not empty, otherwise the working directory. Hidden files, binary files and files ignored by
`.gitignore`, `.ignore` or `.rgignore` are skipped; a file named on the command line never is.
Files are searched on several threads, so their order varies unless `--sort` is given.
`RIPGREP_CONFIG_PATH` and `RIPGREP_THREADS` are read; `--no-config` skips the config file.

Patterns:
- `-e`, `--regexp <pattern>`: a pattern; repeatable. Every positional argument is then a path.
- `-f`, `--file <file>`: read patterns from a file, one per line; `-` is standard input.
- `-F`, `--fixed-strings`: patterns are literal text.
- `-i`, `--ignore-case`; `-S`, `--smart-case`: ignore case, or do so unless a pattern has an uppercase letter; `-s` undoes both.
- `-w`, `--word-regexp`; `-x`, `--line-regexp`: match whole words, or whole lines.
- `-v`, `--invert-match`: search for lines that do not match.
- `-P`, `--pcre2`; `--engine default|pcre2|auto`: PCRE2 syntax (look-around, backreferences), run by .NET's regular expressions.
- `--no-unicode`, `--crlf`: ASCII-only classes, also with `-P`, until a later `--unicode`; `\r\n` ends a line,
  and is written after one that has no ending of its own.
- `-U`, `--multiline`: a match may cross lines; `.` matches a line feed only with `--multiline-dotall` or `(?s)`. The file is
  read into memory whole, and one of more than 1,073,741,791 bytes is refused. `-c` then counts matches, not lines.
- `--null-data`: a NUL byte ends a line, for input and output; no file counts as binary.

Which files:
- `-g`, `--glob <glob>`: search only files matching the glob, or with a leading `!` skip them; it
  overrides ignore files and hiddenness. Repeatable, the last match wins. `--iglob` ignores
  case, as `--glob-case-insensitive` makes every `-g` do.
- `-t`, `--type <type>`; `-T`, `--type-not <type>`: search only, or skip, a file type; `--type-list`
  prints the types; `--type-add <type:glob>` and `--type-clear <type>` change them.
- `-.`, `--hidden`: include hidden files and directories.
- `--no-ignore`: ignore no files listed in ignore files; also `--no-ignore-dot`, `--no-ignore-exclude`,
  `--no-ignore-files`, `--no-ignore-global`, `--no-ignore-parent`, `--no-ignore-vcs` and `--no-require-git`.
- `-u`, `-uu`, `-uuu`: `--no-ignore`, then also `--hidden`, then also `--binary`.
  The last flag wins, so a later `--ignore-vcs`, `--no-hidden` or `--no-binary`, say, undoes that part.
- `--ignore-file <file>`, `--ignore-file-case-insensitive`: one more ignore file; ignore case in ignore files.
- `-d`, `--max-depth <n>`; `--max-filesize <size>`; `-L`, `--follow`; `--one-file-system`.
- `-a`, `--text`; `--binary`: search binary files as text, or as rg searches one that is named.
- `--in <file>`, `--in0 <file>`: read paths from a file, one per line or NUL-separated; `-` is standard input.
- `--sort`, `--sortr path|modified|accessed|created|none`: sort files, ascending or descending, on one thread.
- `-j`, `--threads <n>`: how many threads search.

What is read:
- `-E`, `--encoding <label>`: the files' encoding; `auto` (the default) reads UTF-8 and any byte-order mark.
- `-z`, `--search-zip`: search compressed files, through their decompression programs.
- `--pre <command>`, `--pre-glob <glob>`: search each file's output from this command instead.
- `-m`, `--max-count <n>`; `--max-bytes <size>`; `--stop-on-nonmatch`: stop a file's search early.

What is printed:
- `-n`, `--line-number`; `--column`; `-b`, `--byte-offset`; `-H`, `--with-filename`; `-I`, `--no-filename`; `--heading`.
- `-A`, `-B`, `-C <n>`: lines after, before or around each match; `--passthru` prints every line.
- `-o`, `--only-matching`; `--vimgrep`; `--trim`; `-M`, `--max-columns <n>`; `--max-columns-preview`.
- `-r`, `--replace <text>`: print each match as this text; `$0` is the match, `$1`, `$name` and
  `${name}` a capture group (empty when there is none) and `$$` a dollar sign.
- `--color never|auto|always|ansi`: colour the output; `auto` (the default) does on a terminal, unless `NO_COLOR` is
  set or `TERM` is `dumb`. `-p`, `--pretty`: `--color always --heading --line-number`.
- `--colors <type>:<attribute>:<value>`: change one colour; repeatable. The type is `path`, `line`, `column`, `match` or
  `highlight`, as in `match:fg:green`, `highlight:bg:yellow`, `path:style:bold` and `match:none`.
- `--hyperlink-format <format>`: while output is coloured, make each path a terminal hyperlink: `default`, `vscode` or
  another of rg's aliases, or a URL with `{path}`, `{line}`, `{column}`, `{host}` and `{wslprefix}`. The default is `none`.
- `--hostname-bin <command>`: the program whose output fills `{host}`; otherwise the system's hostname does.
- `-c`, `--count`; `--count-matches`; `--include-zero`; `-l`, `--files-with-matches`; `--files-without-match`.
- `--files`: list the files that would be searched, and search nothing.
- `--json`: one JSON message per line. `binary_offset` tells where the first NUL byte found is, or is null.
- `-q`, `--quiet`; `--stats`; `-0`, `--null`; `--path-separator <byte>`.
- At a terminal, each control character of a path is shown as U+FFFD; a pipe or a file gets the path as it is.
- `--context-separator`, `--field-match-separator`, `--field-context-separator <text>`: escapes such as `\t` and `\x7F` work.
- `--no-messages`, `--no-ignore-messages`: do not print errors about files, or about ignore files.
- `--debug`: tell on standard error why each file is skipped, which ignore files are read, and how the options were resolved;
  `--trace` tells more. Standard output and the exit code stay the same. The last of the two wins.
- `-h`, `--help`, `-V`, `--version`, `--generate <kind>`: rg's own texts, which name options not ported here.

When it is printed:
- Of one file, of standard input, and with `-j1` or `--sort`, matches are printed while the search goes on, and are not held in
  memory. With `tail -f log | snip search x`, a match is printed before more input is waited for.
- To a pipe or file, matches of a file are written in blocks of 8 KiB. `--line-buffered` writes each line at once, as is done on a
  terminal; `--block-buffered` always writes blocks, also when standard input is waited for.
- On several threads each file is printed whole when its search ends, `--line-buffered` or not. So is a file under `-U` whose
  matches may cross lines.

What a pattern may be:
- `--regex-size-limit <size>`: refuse patterns that rg would take more bytes for once compiled; a number, or one with `K`, `M` or `G`.
  The default is 100M. The size is worked out rather than measured, so close to the limit rg can decide otherwise.
  Not for `-P`. `--dfa-size-limit` and `--mmap` are accepted and change no results.
- A pattern that names a NUL byte, as `a\x00`, needs `-a`; it is refused without.
- Bytes that are not UTF-8 match nothing, also not `.` or `[^a]`, except with `--no-unicode`.

Exit codes:
- 0: something matched, and there was no error (with `-q`, whether or not there was one).
- 1: nothing matched, or, on one thread, the program reading the output (as `head -1`) went
  before a matching file was printed whole, and the output is longer than 8 KiB or `--line-buffered`.
- 2: an error: an invalid option or pattern, a path that cannot be read, or, without a path,
  no file left to search.

Example: `snip search -t cs -n "TODO" src` finds TODO in the C# files below `src`, with line numbers.

## snip diff (GNU diff 3.12)

Compare files and folders line by line

- Upstream: diff (https://www.gnu.org/software/diffutils/)
- Status: ported

`snip diff [OPTION]... OLD NEW` compares two files or two directories and writes what GNU diff writes. It writes no file.

- No option, or `--normal`: the normal format (`2c2`, then `<` and `>` lines).
- `-u`, `-U NUM`, `--unified[=NUM]`: the unified format; `-c`, `-C NUM`, `--context[=NUM]`: the context format; with 3 or
  NUM lines of context (`-NUM` gives it too).
- `-e`, `--ed`: an ed script. `-f`, `--forward-ed`: the same in order. `-n`, `--rcs`: the RCS format.
- `-y`, `--side-by-side`: both files in two columns, marked `|` changed, `<` deleted, `>` added. `-W NUM`, `--width=NUM`:
  the width, 130 by default, at most 1000000. `--left-column`: write a common line once. `--suppress-common-lines`.
- `-p`, `--show-c-function`: head each hunk with its C function. `-F RE`, `--show-function-line=RE`: with the line RE matches.
- `-r`, `--recursive`: compare the directories found in the directories too.
- `-q`, `--brief`: say only that files differ. `-s`, `--report-identical-files`: say when they are the same.
- `-N`, `--new-file`: compare a file that is not there as an empty one. `-P`, `--unidirectional-new-file`: only a first one.
- `-x PAT`, `--exclude=PAT`: leave out names in directories that match PAT. `-X FILE`, `--exclude-from=FILE`: PAT per line.
- `-S FILE`, `--starting-file=FILE`: start a directory comparison at that name. `--ignore-file-name-case`,
  `--no-ignore-file-name-case`: whether names that differ in case are the same.
- `--from-file=FILE`: compare FILE to every operand. `--to-file=FILE`: every operand to FILE.
- `--no-dereference`: compare symbolic links by the words they hold, not the files they lead to. Standard input beside a
  link ends with exit code 2.
- `-l`, `--paginate`: pass each comparison's output through `/usr/bin/pr`, headed by its command line. Windows has none, so
  there a run with something to paginate ends with exit code 2. The MCP server refuses it: it starts a program.
- `-L LABEL`, `--label=LABEL`: the name to show for a file, once for each.
- `-i`, `--ignore-case`: ignore the case of letters. `-w`, `--ignore-all-space`: ignore white space.
- `-b`, `--ignore-space-change`: ignore how much white space. `-Z`, `--ignore-trailing-space`: at line ends.
- `-E`, `--ignore-tab-expansion`: tabs or spaces. `--strip-trailing-cr`: a CR before a newline.
- `-B`, `--ignore-blank-lines`: ignore changes of empty lines. `-I RE`, `--ignore-matching-lines=RE`: of lines RE matches.
  RE is a basic regular expression, as grep reads it.
- `-t`, `--expand-tabs`: write tabs as spaces. `-T`, `--initial-tab`: put a tab before each line. `--tabsize=NUM`.
  `--suppress-blank-empty`: no white space before an empty line.
- `-d`, `--minimal`: take longer to find fewer changes. `--horizon-lines=NUM`. `--binary`: accepted.
- `-a`, `--text`: compare binary files line by line.
- `-D NAME`, `--ifdef=NAME`: both files merged, what differs inside `#ifdef NAME` lines.
- `--old-group-format=GFMT`, `--new-group-format`, `--changed-group-format`, `--unchanged-group-format`: write both files as
  groups of lines. In GFMT `%<`, `%>` and `%=` are the first file's, the second's and the common lines; `%(A=B?T:E)`,
  `%dn` and the other numbers, `%c'C'` and `%%` as GNU diff's manual has them.
- `--line-format=LFMT`, `--old-line-format`, `--new-line-format`, `--unchanged-line-format`: how each of those lines is
  written: `%L` the line, `%l` without its newline, `%dn` its number.
- A format's widths and precisions add up to at most 1000000. Through the API and the MCP server a run that pads to more
  than 100000000 columns in all ends with exit code 2. These options compare two files, not two folders.
- `--color[=never|always|auto]`: colour the normal, context, unified and side by side formats; `auto`, which `--color`
  alone means, only on a terminal. `--palette=PALETTE`: the colours, `rs=0:hd=1:ad=32:de=31:ln=36` by default.
- `--`: what follows is an operand.
- `-` as an operand is standard input. A directory beside a file means the file of that name in it.
- `--help`: the options taken. `-v`, `--version`: one line, "snip diff, following GNU diff 3.12". Both exit 0.
- Exit codes: 0 the same, 1 different, 2 trouble (also an option not yet ported).
- Files with a NUL byte near their start are binary unless `-a`: only whether they differ is said.
- Not yet ported: `--speed-large-files` (`-H`).

Examples:

```
snip diff old.txt new.txt
snip diff -u old.txt new.txt
snip diff -c -p old.c new.c
snip diff -y -W 80 --suppress-common-lines old.txt new.txt
snip diff -uB -I "^#" old.conf new.conf
snip diff --color=always -u old.txt new.txt
snip diff -D NEW_API old.h new.h
snip diff --unchanged-line-format= --old-line-format="-%dn:%L" --new-line-format="+%dn:%L" old.txt new.txt
snip diff -rq old-folder new-folder
snip diff -ruN -x "*.log" old-folder new-folder
```

## Exit codes

A ported command returns its upstream's own exit codes. Snip itself returns:

- `0`: success (`--help`, `--version`, `--ai-help`).
- `2`: the command line was not understood (an unknown command or `--ai-help` category), or the command is not yet ported. A message goes to standard error.

## Output

Standard output carries results only; standard error carries diagnostics only. Snip has no option of its own for the
form of the output: each command has its upstream's options. For a program that reads the output:

- `snip search --json TODO src`: one JSON message per line.
- `snip disk -o- src`: gdu's JSON export of the directory `src`.
- `snip csv csvjson data.csv`: a CSV file as a JSON array; `snip csv csvjson --stream data.csv`: one JSON object
  per line; `snip csv csvstat --json data.csv`: a CSV file's statistics as JSON.
- `snip json -c . data.json`: each JSON value on one line.
- `snip data --icsv --ojson cat data.csv`: records as JSON; `snip data --icsv --ojsonl cat data.csv`: one JSON object per line.
- Text whose names or lines end in NUL, so that a line break in one does no harm: `snip find -0`,
  `snip search -l -0 TODO src`, `snip fuzzy -f TODO --print0`, `snip duplicates -0 -e` (which also reads its names so),
  `snip json --raw-output0 .name data.json`.

`snip list`, `snip view` and `snip diff` write text only.
