namespace Snip.Diff;

/// <summary>The <c>snip --ai-help diff</c> section.</summary>
internal static class DiffAiHelp
{
    /// <summary>Gets the Markdown.</summary>
    public static string Text { get; } = """
        ## snip diff (GNU diff 3.12)

        `snip diff [OPTION]... OLD NEW` compares two files line by line and writes what GNU diff writes. It only reads.

        - No option, or `--normal`: the normal format (`2c2`, then `<` and `>` lines).
        - `-u`, `-U NUM`, `--unified[=NUM]`: the unified format, with 3 or NUM lines of context.
        - `--`: what follows is an operand.
        - `-` as an operand is standard input. A directory beside a file means the file of that name in it.
        - Exit codes: 0 the same, 1 different, 2 trouble (also an option, or a comparison of two directories, not yet ported).
        - Files with a NUL byte near their start are binary: only whether they differ is said.
        - Not yet ported: every other option of GNU diff, such as `-r`, `-q`, `-i`, `-w`, `-b`, `-c`, `-y` and `--label`,
          and comparing two directories.

        Examples:

        ```
        snip diff old.txt new.txt
        snip diff -u old.txt new.txt
        snip diff -U1 - new.txt
        ```
        """;
}
