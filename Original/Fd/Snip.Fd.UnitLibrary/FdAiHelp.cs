namespace Snip.Fd;

/// <summary><c>snip find</c>'s section of <c>snip --ai-help</c>: the options it takes today and its exit codes.</summary>
internal static class FdAiHelp
{
    /// <summary>The Markdown section.</summary>
    public const string Text = """
        ## snip find (fd 10.5.2)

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

        """;
}
