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
`snip_list`, `snip_view`, `snip_csv`, `snip_json` and `snip_data`. A command that is not ported yet says so in its
tool's description, and every call to it returns exit code 2.

A call takes two properties, and either may be left out:

| Property | Meaning |
| --- | --- |
| `arguments` | The command-line arguments, an array of strings in the upstream tool's own options. No shell reads them. |
| `standardInput` | Text the command reads as standard input. |

The result is a JSON object with `exitCode`, `standardOutput` and `standardError`. A nonzero exit code is not marked
as a tool error, because it means what the upstream tool says it means.

## What it refuses

The server never starts a program and never creates, changes or deletes a file. No option or setting changes that. It
does not matter whether the call's arguments, an environment variable or a configuration file asks for it.

| Tool | Refused |
| --- | --- |
| `snip_find` | `-x`/`--exec`, `-X`/`--exec-batch` |
| `snip_search` | `--pre`, and `-z`/`--search-zip` on a compressed file, also from the `RIPGREP_CONFIG_PATH` file |
| `snip_disk` | `-o`/`--output-file` with a file name; `-o -` works |
| `snip_csv` | `in2csv --write-sheets`; csvsql and sql2csv creating or changing a database file |
| `snip_data` | `system`, `exec`, and output redirected to a file or a command |

The other tools only read; `snip_fuzzy`'s interactive finder, which can run commands, is not available yet. A refused call
returns exit code 2, a message in `standardError` and no output, and is marked as a tool error. The database refusal is
SQLite's own instead: `attempt to write a readonly database`, exit code 1. For any of these, run `snip` at the command line.

The server can read every file that the user who starts it can read.
