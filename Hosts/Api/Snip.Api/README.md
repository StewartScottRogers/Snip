# Snippy.Snip.Api

The Snippy.Snip.Api NuGet package: bundles Snip.Api.UnitLibrary with every command, and SnipClients.CreateDefault() returns a client that runs all of them.

```csharp
SnipClient client = SnipClients.CreateDefault();
SnipResult folder = await client.RunAsync(["search", "TODO"]);          // searches the working folder
SnipResult empty = await client.RunAsync(["search", "TODO"], "");       // searches the empty input: exit code 1
SnipResult text = await client.RunAsync(["search", "TODO"], "TODO\n");  // searches the text
```

## Standard input

The second argument of `RunAsync` stands for standard input. The calling process's own standard input is never read.

| Given | Means |
|---|---|
| omitted or `null` | No standard input. `search` without a path searches the working folder. A command that reads standard input all the same reads nothing from it. |
| `""` | Empty piped input, as at the command line. `search` without a path searches it and exits 1. |
| other text | That text, piped to the command. |

`null` and `""` differ only for `search`. Either way `list` without a file lists nothing, where at a terminal it lists the
working folder; name `.` to list it.

A path of `-`, as in `["search", "TODO", "-"]`, reads the text whatever it is.

In 0.1.0-preview.6 and earlier, `""` was the default and meant no standard input, and `null` threw. Code compiled against
those versions still passes `""` where it omitted the argument, until it is compiled again.

Part of [Snip](https://github.com/StewartScottRogers/Snip), the tool the [Snippy cookbook](https://snippy.ohreallymedia.com/) teaches.
