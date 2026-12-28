using Snip.Gdu.Tui;

namespace Snip.Gdu;

/// <summary><c>snip disk</c>'s section of <c>snip --ai-help</c>: the options it takes today and its exit codes.</summary>
internal static class GduAiHelp
{
    /// <summary>Gets the Markdown section. The terminal UI's keys come from its own help, so porting one changes the section.</summary>
    public static string Text { get; } = $"""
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
        - `-D`, `--db <file>`: also store the scan in an SQLite database, replacing the one there; a file gdu did not
          make is refused. `-r`, `--read-from-storage`: list the scan of that same directory from `--db` without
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
        {KeyList(GduTuiKeys.Ported)}
        - Keys not yet ported, which only say so:
        {KeyList(GduTuiKeys.NotYetPorted)}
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

        Not yet ported (exit 2, "not yet ported from gdu"): a database directory such as `--db scan.badger`.

        Not supported, by design (exit 2, "not supported, by design"), because Snip never touches the
        network: `--web`, `--enable-profiling` and `--self-update`.

        Exit codes:
        - 0: the listing, export, help or version was printed; directories that could not be read are
          reported on standard error (`gdu: cannot read directory ...`) and skipped.
        - 1: an error, printed as one `Error: ...` line on standard error: an unknown or malformed
          option, a root that does not exist or is nested in another, contradicting options, a bad
          pattern, time value, export file, JSON input or `--db` database.
        - 2: an option not yet ported, or refused for good.

        Example: `snip disk -np .` lists the working directory's entries by size.

        """.ReplaceLineEndings("\n");

    private static string KeyList(IReadOnlyList<(string Keys, string Description)> keys) =>
        string.Join('\n', keys.Select(key => $"  - `{key.Keys}`: {key.Description}"));
}
