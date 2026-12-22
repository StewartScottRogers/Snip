namespace Snip.Gdu;

/// <summary><c>snip disk</c>'s section of <c>snip --ai-help</c>: the options it takes today and its exit codes.</summary>
internal static class GduAiHelp
{
    /// <summary>The Markdown section.</summary>
    public const string Text = """
        ## snip disk (gdu 6.0.0)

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
        - Accepted with no effect on the listing, as in gdu: the terminal UI's options.

        Terminal UI (standard output is a terminal and none of `-n`, `-p`, `-s`, `-t`, `-o` or `--no-prefix` is
        given, or `--interactive`):
        - Keys: arrows or `hjkl`, `g`/`G` and page up/down move, enter opens; `n`, `s`, `C`, `M` sort by name,
          size, item count, mtime (again turns the order around); `a`, `B`, `c`, `m` toggle apparent size,
          bars relative to the largest, item count, mtime; `I` ignores an item; `?` lists every key; `q`
          quits, `Q` quits and prints the current directory. During a scan esc stops it and lists what was found.
        - Options: `-a`, `-B`, `-C`, `-M` start with those columns; `-c` no colours; `-u` ASCII bars; `--si`;
          `--show-symlink-target`; `--no-confirm-quit`; `--ctrl-c-quits`; `-f` browses an export.
        - Not yet ported: rescanning, marking, deleting, trash, viewing and opening files, shell, clipboard,
          item info, name and type filters, export and preview during a scan (the key says so), and the config
          file's `style:` and `sorting:`.

        Not yet ported (exit 2, "not yet ported from gdu"): `--mouse`, `--collapse-path`, `--change-cwd` and
        `--browse-parent-dirs` in the terminal UI, `--db`, `--read-from-storage`, `--show-disks`,
        `--archive-browsing`, `--write-config`, `--log-file`, `--show-annexed-size`,
        `--exclusive-size` off Windows, an export with `-s`, `-t` or `--depth`, and the scripts'
        hidden `__complete` command.

        Not supported, by design (exit 2, "not supported, by design"), because Snip never touches the
        network: `--web`, `--enable-profiling` and `--self-update`.

        Exit codes:
        - 0: the listing, export, help or version was printed; directories that could not be read are
          reported on standard error (`gdu: cannot read directory ...`) and skipped.
        - 1: an error, printed as one `Error: ...` line on standard error: an unknown or malformed
          option, a root that does not exist or is nested in another, contradicting options, a bad
          pattern, time value, export file or JSON input.
        - 2: an option not yet ported, or refused for good.

        Example: `snip disk -np .` lists the working directory's entries by size.

        """;
}
