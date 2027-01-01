namespace Snip.Diff;

/// <summary>What <c>--help</c> and <c>--version</c> write: Snip's own words, none of GNU diff's (ADR-0596).</summary>
internal static class DiffHelpText
{
    /// <summary>What <c>-v</c> and <c>--version</c> write.</summary>
    public const string Version = "snip diff, following GNU diff 3.12\n";

    /// <summary>Gets what <c>--help</c> writes: every option that is taken.</summary>
    // A Windows checkout gives this file, and so the literal, CRLF line ends; snip writes LF.
    public static string Help { get; } = """
        Usage: snip diff [OPTION]... OLD NEW
        Compare two files or two directories line by line, following GNU diff 3.12.
        An operand - is standard input, and -- ends the options.

        Output formats:
          --normal                        2c2, then < and > lines (the default)
          -u, -U NUM, --unified[=NUM]     unified, with 3 or NUM lines of context (-NUM gives it too)
          -c, -C NUM, --context[=NUM]     context, with 3 or NUM lines of context
          -e, --ed                        an ed script
          -f, --forward-ed                an ed script in the files' order
          -n, --rcs                       RCS format
          -y, --side-by-side              two columns
          -W NUM, --width=NUM             columns of side by side output (130)
          --left-column                   side by side, a common line once
          --suppress-common-lines         side by side, no common lines
          -q, --brief                     say only that files differ
          -s, --report-identical-files    say when files are the same
          -p, --show-c-function           head each hunk with its C function
          -F RE, --show-function-line=RE  head each hunk with the last line RE matches
          -L LABEL, --label=LABEL         the name to show for a file, once for each
          -t, --expand-tabs               write tabs as spaces
          -T, --initial-tab               put a tab before each line
          --tabsize=NUM                   columns between tab stops (8)
          --suppress-blank-empty          no white space before an empty line
          -l, --paginate                  pass each comparison through pr (none on Windows)
          --color[=WHEN]                  never, always or auto
          --palette=PALETTE               the colours

        Directories and operands:
          -r, --recursive                 compare the directories found in them too
          --no-dereference                compare symbolic links, not what they lead to
          -N, --new-file                  compare a missing file as an empty one
          -P, --unidirectional-new-file   the same, for a missing first file only
          -x PAT, --exclude=PAT           leave out names that match PAT
          -X FILE, --exclude-from=FILE    leave out names that match a line of FILE
          -S FILE, --starting-file=FILE   start a directory comparison at FILE
          --ignore-file-name-case         names that differ in case are the same
          --no-ignore-file-name-case      they are not (the default)
          --from-file=FILE1               compare FILE1 to every operand
          --to-file=FILE2                 compare every operand to FILE2

        What is ignored, and how files are read:
          -i, --ignore-case               the case of letters
          -E, --ignore-tab-expansion      whether tabs or spaces were used
          -Z, --ignore-trailing-space     white space at a line's end
          -b, --ignore-space-change       how much white space there is
          -w, --ignore-all-space          all white space
          -B, --ignore-blank-lines        changes of empty lines
          -I RE, --ignore-matching-lines=RE
                                          changes of lines RE matches
          -a, --text                      compare binary files line by line
          --strip-trailing-cr             drop a CR before a newline
          --binary                        read and write as binary (matters on Windows)

        Merged and formatted output, of two files:
          -D NAME, --ifdef=NAME           both files merged with #ifdef NAME
          --old-group-format=GFMT, --new-group-format=GFMT
          --changed-group-format=GFMT, --unchanged-group-format=GFMT
                                          how each group of lines is written
          --line-format=LFMT, --old-line-format=LFMT
          --new-line-format=LFMT, --unchanged-line-format=LFMT
                                          how each line is written

        Search and help:
          -d, --minimal                   take longer to find fewer changes
          --horizon-lines=NUM             common lines compared around the changes
          --help                          write this help
          -v, --version                   write what this is

        Exit status: 0 the files are the same, 1 they differ, 2 trouble.

        """.ReplaceLineEndings("\n");
}
