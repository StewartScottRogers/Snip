namespace Snip.Fzf;

/// <summary><c>snip fuzzy</c>'s section of <c>snip --ai-help</c>: the options it takes and its exit codes.</summary>
internal static class FzfAiHelp
{
    /// <summary>The Markdown section.</summary>
    public const string Text = """
        ## snip fuzzy (fzf 0.76.0)

        Usage: `printf 'a\nb\n' | snip fuzzy -f QUERY [options]` - fzf's own options, output and exit codes.
        Agents and scripts want `-f`/`--filter QUERY`: it reads candidates from standard input, prints the
        matching lines best first and exits. Without `-f` the interactive finder opens on the terminal, for a
        person to pick lines: from standard input, else from `FZF_DEFAULT_COMMAND`, else the files below the
        working directory. Without a terminal, and always in the .NET API and the MCP server, it exits 2 with
        fzf's error and runs nothing. Options are read from `FZF_DEFAULT_OPTS_FILE` and
        `FZF_DEFAULT_OPTS` before the command line.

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
        The finder takes fzf's interactive options (`--multi`, `--height`, `--bind`, `--preview` and the rest);
        `-f` checks and ignores them. Not supported: `--listen` and `--listen-unsafe` (exit 2: snip never opens a
        network port); `--tmux` and `--popup` are accepted and the finder stays in the terminal.

        Exit codes: 0 at least one match, 1 no match, 2 an error (the message on stderr, no prefix),
        130 the finder was aborted, or that of a `become` command.
        """;
}
