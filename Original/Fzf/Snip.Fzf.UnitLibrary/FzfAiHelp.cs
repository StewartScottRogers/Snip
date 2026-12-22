namespace Snip.Fzf;

/// <summary><c>snip fuzzy</c>'s section of <c>snip --ai-help</c>: the options it takes today and its exit codes.</summary>
internal static class FzfAiHelp
{
    /// <summary>The Markdown section.</summary>
    public const string Text = """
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
        Interactive options (`--height`, `--bind`, `--preview` and the rest) are checked and ignored.

        Exit codes: 0 at least one match, 1 no match, 2 an error (the message on stderr, no prefix)
        or a mode not yet ported.
        """;
}
