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

The server runs with the rights of the user who starts it and does not confine which files a command can reach.
One thing is refused: `snip_csv`'s csvsql and sql2csv read sqlite database files but never create or change one. Run
`snip csv csvsql` at the command line for that.
