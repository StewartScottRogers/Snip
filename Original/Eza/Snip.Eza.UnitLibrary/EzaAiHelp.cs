namespace Snip.Eza;

/// <summary><c>snip list</c>'s section of <c>snip --ai-help</c>: the options it takes today and its exit codes.</summary>
internal static class EzaAiHelp
{
    /// <summary>The Markdown section.</summary>
    public const string Text = """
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
          `-D`/`--only-dirs`, `-f`/`--only-files`, `--show-symlinks`, `--no-symlinks`, `-I`/`--ignore-glob 'GLOB|GLOB'`,
          `--git-ignore` (what git ignores in the repository of a FILE; a tracked file stays unless its directory is ignored).
        - Sorting: `-s`/`--sort name|Name|.name|.Name|size|ext|Ext|date|age|changed|accessed|created|type|none`
          (and `inode`, except on Windows),
          `-r`/`--reverse`, `--group-directories-first`, `--group-directories-last`.
        - Long view: `-h`/`--header`, `-i`/`--inode`, `-o`/`--octal-permissions`, `-H`/`--links`, `-b`/`--binary`,
          `-B`/`--bytes`, `-S`/`--blocksize`, `-g`/`--group`, `-n`/`--numeric`, `-t`/`--time FIELD`, `-m`, `-u`,
          `--changed`, `-U`, `--time-style default|iso|long-iso|full-iso|relative|+FORMAT`, `-O`/`--flags`, `-Z`/`--context`,
          `--no-permissions`, `--no-filesize`, `--no-user`, `--no-time`, `--no-git`. On Windows the permissions column
          shows file attributes and there is no inode, links, blocks, user or group column.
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
        Not yet ported (exit 2 with a message): `--total-size`, `-M`/`--mounts`, `-@`/`--extended`, `-X`/`--dereference`, `--smart-group`,
        `--short-nix`.

        Example: `snip list -1 --group-directories-first src` prints the directories of `src`, then its files, one per line.

        Exit codes: 0 success (an empty listing too); 2 a command-line error (unknown option, invalid value; eza's
        message on stderr), a FILE that does not exist (`"nosuch": <OS message> (os error 2)` on stderr; the other
        FILEs are still listed) or an option not yet ported; 3 strict mode (`EZA_STRICT` set) refusing options that do
        not combine, `-T` with `-aa`, or an invalid `COLUMNS` or `EZA_ICON_SPACING`.
        """;
}
