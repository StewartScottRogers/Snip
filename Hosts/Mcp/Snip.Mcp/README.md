# Snippy.Snip.Mcp

`snip-mcp`, an MCP server that offers [Snip](https://github.com/StewartScottRogers/Snip)'s commands to AI agents
over standard input and output. Snip is the tool the [Snippy cookbook](https://snippy.ohreallymedia.com/) teaches.

## Run it

```
dnx Snippy.Snip.Mcp
```

An MCP client starts the server and talks to it; [MCP setup](https://stewartscottrogers.github.io/Snip/mcp/) shows
how to configure one. The server takes no options, reads no settings and never touches the network. It exits 0 when
its input ends.

## Tools

There is one tool per Snip command: `snip_find`, `snip_search`, `snip_fuzzy`, `snip_duplicates`, `snip_disk`,
`snip_list`, `snip_view`, `snip_csv`, `snip_json`, `snip_data` and `snip_diff`. A command that is not ported yet says so in its
tool's description, and every call to it returns exit code 2.

A call takes two properties, and either may be left out:

| Property | Meaning |
| --- | --- |
| `arguments` | The command-line arguments, an array of strings in the upstream tool's own options. No shell reads them. |
| `standardInput` | Text the command reads as standard input, as if piped to it. |

`""` and a left-out `standardInput` differ. `""` is empty piped input: `snip_search` without a path searches it, finds nothing
and returns exit code 1, `snip_list` without a file lists nothing and `snip_fuzzy` with `-f` matches nothing. Left out, there is no
standard input: `snip_search` without a path searches the working folder, `snip_list` without a file lists it, `snip_fuzzy` with
`-f` matches the files in it (`FZF_DEFAULT_COMMAND` is not read), and a `snip_csv` tool without a file answers as at a terminal where nothing is typed. The
server's own standard input, which carries the protocol, is never given to a command.

The result is a JSON object with `exitCode`, `standardOutput` and `standardError`. A nonzero exit code is not marked
as a tool error, because it means what the upstream tool says it means.

One call returns at most 500,000 characters, standard output and standard error together. A command that writes more is
stopped, and the call returns a tool error that says so, with none of the output: ask for less, or run `snip` at the
command line. At most 16 calls are in progress at once; one more is refused with a tool error, to be called again later.

Each call runs in a process of its own, a second run of `snip-mcp`, and may hold as much memory as the server gives it: up to
2 GB, and less on a small computer, in a small container or while other calls are in progress. All calls together get at most
three quarters of the memory that is free, and a call is refused when too little is. A call that needs more, or whose input is nested too deeply for its command, returns a tool
error that says so, with none of the output; the server and the other calls go on. Cancelling a call ends its process.

A call whose command does nothing but wait for 30 seconds is stopped with a tool error, for example one that names a pipe that nothing
writes to. A call that has not been answered after 2 hours is stopped too, whatever its command is doing. `snip` at the command
line has neither limit, as the upstream tools have none.

## Turn it off

Create the file `%LOCALAPPDATA%\darkfactory\tools-off` (on Linux and macOS, `~/.local/share/darkfactory/tools-off`). The server
goes on running and lists its tools, and every call answers that it is switched off. Delete the file to turn it on. The same
file turns off Oh Really Media's other tools.

When no process can be started to run a command three calls in a row, the server starts no more until it is started again, and
says so.

## A call reads its arguments, not the user's settings

A call takes options from its arguments alone, so it means the same on every computer. The upstream tools' configuration files and
option variables are not read, though `snip` at the command line reads them. Pass an option in the call instead. Ignored are:

| Tool | Ignored |
| --- | --- |
| `snip_view` | bat's `config` files, `BAT_*`, `PAGER`, custom syntaxes and themes |
| `snip_search` | `RIPGREP_CONFIG_PATH`, `RIPGREP_THREADS` |
| `snip_fuzzy` | `FZF_DEFAULT_OPTS`, `FZF_DEFAULT_OPTS_FILE`, `FZF_DEFAULT_COMMAND` |
| `snip_disk` | `gdu.yaml` files, `BLOCK_SIZE`, `BLOCKSIZE` |
| `snip_data` | `.mlrrc` files, `MLRRC`, `MLR_*` |
| `snip_json` | the file `~/.jq`, `JQ_COLORS` |
| `snip_find` | fd's own `fd/ignore` file |
| `snip_list` | `EZA_*`, `EXA_*` |
| `snip_csv` | `PYTHONIOENCODING` |
| every tool | `COLUMNS`, `LINES`, `LS_COLORS`, `NO_COLOR`, `CLICOLOR`, `CLICOLOR_FORCE` |

Files that the arguments name are read, such as gdu's `--config-file`. So are ignore files such as `.gitignore`, git's own global
excludes file, and the time zone. jq's `$ENV` and Miller's `ENV` show every variable.

## What a call may do

A call only reads. No tool creates, changes or deletes a file, starts a program or opens the terminal, whatever its
arguments or the environment say. The one program the server starts is itself, to run
a call; nothing a client sends is on its command line. Refused, among others:

| Tool | Refused |
| --- | --- |
| `snip_find` | `-x` and `-X` |
| `snip_search` | `--pre`, `--hostname-bin`, and `-z`, which runs decompressors |
| `snip_fuzzy` | bindings that run a command, and `--history` |
| `snip_disk` | `-o` with a file, `--db` unless `-r` reads from it, and `--interactive` |
| `snip_view` | `--paging=always`, which runs a pager |
| `snip_csv` | `in2csv --write-sheets`; csvsql and sql2csv read sqlite database files but never create or change one |
| `snip_data` | output redirects and pipes, the `tee` and `split` verbs, `system` and `exec` |

A refused call returns exit code 2 and says what was refused in `standardError` (csvsql and sql2csv return 1 and SQLite's
message). Run the same command with `snip` at the command line, which allows all of it.

The server reads with the rights of the user who starts it and does not confine which files a command can read.
