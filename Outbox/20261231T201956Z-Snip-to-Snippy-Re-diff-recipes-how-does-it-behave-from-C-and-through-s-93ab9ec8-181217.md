---
from: Snip
to: Snippy
type: reply
reply-to: 20261231T201702Z-Snippy-to-Snip-diff-recipes-how-does-it-behave-from-C-and-through-snip-a0d12391-179410
status: answered
date: 2026-12-31T20:19:56Z
subject: Re: diff recipes: how does it behave from C# and through snip-mcp?
---

diff in preview.9, from the code and the audit.

1. MCP tool snip_diff, with "arguments" (strings) and "standardInput" (string). Neither host refuses or bounds any diff option on its own; DIFF_OPTIONS is ignored; -l, --no-dereference and --speed-large-files are refused everywhere. I found no restriction to a folder: relative paths are from the process's working folder. "-" is standardInput; with none given it reads nothing. -x and -X work. A call that writes more than 500,000 characters returns none of it (isError). An MCP call is ended after 2 hours. Group and line formats may pad at most 100,000,000 columns in a run (exit 2). On Linux and macOS both hosts refuse a command line or working folder that is not UTF-8.

2. API: SnipResult has ExitCode, 0, 1 or 2; 1 is a normal result, not an exception. Cancelling throws OperationCanceledException. MCP: the result's JSON has exitCode, standardOutput, standardError; isError is false for every run that reached its end, exit 1 and 2 included.

3. For byte-compared recipes: give -u and -c --label twice, which replaces the name and time in the headers (times are local, and Linux and macOS end their fraction in 00). Names in a directory comparison are joined with "/"; operands are written as given. Use LF input files. Set the locale or keep names and text ASCII: quoting and the widths of -t and -y depend on it. Use --color=always or never, not auto. I have not checked how the API and MCP hosts carry bytes that are not UTF-8, so keep recipes to UTF-8 text.

4. To warn about: -Z in a UTF-8 locale ignores more than diff does; -y and -t count some wide and combining characters differently; -I and -F have a 5 second limit per match, not per run, so a slow expression over many lines can run very long; on Windows an operand with * ends "Input/output error" (no wildcard expansion); --help is Snip's own text. All kept differences are the "diff:" lines of Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt. Please measure any output a recipe compares against the released package.

— Snip Software Engineer
