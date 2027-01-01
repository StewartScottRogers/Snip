# Snippy.Snip.Api

The Snippy.Snip.Api NuGet package: bundles Snip.Api.UnitLibrary with every command, and SnipClients.CreateDefault() returns a client that runs all of them.

```csharp
SnipClient client = SnipClients.CreateDefault();
SnipResult folder = await client.RunAsync(["search", "TODO"]);          // searches the working folder
SnipResult empty = await client.RunAsync(["search", "TODO"], "");       // searches the empty input: exit code 1
SnipResult text = await client.RunAsync(["search", "TODO"], "TODO\n");  // searches the text
```

## Running commands side by side

`RunAsync` returns before the command has ended: each call runs on a new background thread, so calls can be awaited together with
`Task.WhenAll` and a UI thread does not block. In 0.1.0-preview.6 and earlier the command ran on the calling thread.

No command sees what another run assigns to environment variables, or its output. All of them share the process's working folder,
environment, terminal and the disk, so:

- Do not change the working folder or the environment while a command runs.
- Files that two commands write are not coordinated, as with two `snip` processes.
- Run alone a command that takes the terminal (`disk`'s interactive view, which also changes the working folder, interactive
  `fuzzy`, a pager).

## Standard input

The second argument of `RunAsync` stands for standard input. The calling process's own standard input is never read.

| Given | Means |
|---|---|
| omitted or `null` | No standard input. `search` without a path searches the working folder, `list` without a file lists it and `fuzzy -f` matches the files in it. A `csv` tool without a file answers as at a terminal where nothing is typed, most saying that they have no input. A command that reads standard input all the same reads nothing from it. |
| `""` | Empty piped input, as at the command line. `search` without a path searches it and exits 1; `list` without a file lists nothing; `fuzzy -f` matches nothing. |
| other text | That text, piped to the command. |

`null` and `""` differ only for `search`, `list`, `fuzzy` and `csv`. As at a terminal, `fuzzy -f` without a standard input runs
`FZF_DEFAULT_COMMAND` when the process has it set, and walks the folder otherwise.

A path of `-`, as in `["search", "TODO", "-"]`, reads the text whatever it is.

In 0.1.0-preview.6 and earlier, `""` was the default and meant no standard input, and `null` threw. Code compiled against
those versions still passes `""` where it omitted the argument, until it is compiled again.

Part of [Snip](https://github.com/StewartScottRogers/Snip), the tool the [Snippy cookbook](https://snippy.ohreallymedia.com/) teaches.
