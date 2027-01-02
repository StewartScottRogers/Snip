# Snip

**Snip cuts what you need out of files and data, and leaves the rest as it was.** Part of [Oh Really Media](https://www.ohreallymedia.com/).

[![CI](https://github.com/StewartScottRogers/Snip/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/StewartScottRogers/Snip/actions/workflows/ci.yml?query=branch%3Amaster) [![Integration tests: passed out of run on each platform](https://github.com/StewartScottRogers/Snip/raw/gource/integration/badge.svg)](https://github.com/StewartScottRogers/Snip/actions/workflows/integration.yml?query=branch%3Awork%2Fdark-factory) [![Code coverage: lines and branches](https://github.com/StewartScottRogers/Snip/raw/gource/coverage/badge.svg)](https://stewartscottrogers.github.io/Snip/coverage/)

## What it is

Snip is one command line, written in C# on .NET 10, for finding one thing in something large: a file in a deep folder
tree, a line in a long log, a value in a JSON document, a column in a wide spreadsheet. Its commands take the options of
tools people already trust and aim to give the same output and exit codes. It never touches the network.

It is for people at a terminal, .NET code and AI agents, and it is the tool the
[Snippy cookbook](https://snippy.ohreallymedia.com/) teaches. Its sibling is Surly, which teaches surl and Curl.

It is early: every release so far is a preview, and some parts of the ported tools are still missing. A missing part
says so, mostly with `not yet ported` and exit code 2.

## What's in it

| Name | What it does | State |
| --- | --- | --- |
| `snip find` | Finds files and folders (as fd) | released (preview) |
| `snip search` | Searches file contents (as ripgrep) | released (preview) |
| `snip fuzzy` | Ranks lines by fuzzy match (as fzf) | released (preview) |
| `snip duplicates` | Reports identical files (as duff) | released (preview) |
| `snip disk` | Shows disk usage (as gdu) | released (preview) |
| `snip list` | Lists folders (as eza) | released (preview) |
| `snip view` | Shows files with highlighting (as bat) | released (preview) |
| `snip csv` | Filters and converts CSV (as csvkit) | released (preview) |
| `snip json` | Queries JSON (as jq) | released (preview) |
| `snip data` | Transforms records (as Miller) | released (preview) |
| `snip diff` | Compares files and folders (as GNU diff) | released (preview) |
| `snip archive` | Reads the files inside tar and zip archives | design only |
| `Snippy.Snip` | The command line, as a .NET tool | released (preview) |
| `Snippy.Snip.Api` | Runs Snip commands inside .NET code | released (preview) |
| `Snippy.Snip.Mcp` | `snip-mcp`, an MCP server for AI agents | released (preview) |

## Install and use

With the .NET 10 SDK:

```sh
dotnet tool install Snippy.Snip --prerelease --tool-path tools
./tools/snip --version
```

Add `tools` to your `PATH`, or use `--global` in place of `--tool-path tools`, to type `snip` alone. Builds for Windows,
Linux and macOS are on the [releases page](https://github.com/StewartScottRogers/Snip/releases).

```sh
snip find -e json             # every .json file below here
snip json -r .name d.json     # one value out of a JSON file
snip csv csvcut -c two c.csv  # one column out of a CSV file
```

## For AI agents

Start at [`llms.txt`](https://stewartscottrogers.github.io/Snip/llms.txt), a short map of every resource. It leads to:

- [`resources.json`](https://github.com/StewartScottRogers/Snip/releases/download/preview/resources.json): every file of the rolling preview with `url`, `sha256`, `size`, `kind`, `platform` and how to use it.
- [MCP setup](https://stewartscottrogers.github.io/Snip/mcp/): configuration for each MCP client. `snip-mcp` serves one tool per command over stdio.
- `snip --ai-help`, built into the program: lists the commands and says which are ported.

```sh
snip --ai-help        # lists the commands
snip --ai-help find   # one command, as Markdown
```

## Watch and track

### History video

<a href="https://stewartscottrogers.github.io/Snip/" target="_blank"><img src="https://github.com/StewartScottRogers/Snip/raw/gource/gource.gif" alt="Gource animation of Snip's commit history across every branch - click to watch in 4K, full screen" width="800"></a>

[▶ Watch in 4K, full screen](https://stewartscottrogers.github.io/Snip/). Every commit on every branch, human and AI,
drawn by [Gource](https://gource.io) and re-rendered after new commits, at most every three hours.

### Code coverage

[![Code coverage: lines and branches covered across every production library - click for the full report](https://github.com/StewartScottRogers/Snip/raw/gource/coverage/badge.svg)](https://stewartscottrogers.github.io/Snip/coverage/)

Every production library is held to 100% line and branch coverage, cyclomatic complexity of at most 10 and a CRAP score
of at most 30. The [full report](https://stewartscottrogers.github.io/Snip/coverage/) shows each library against those
gates and every member that misses one. It is measured on Windows.

### Tests

[![Integration tests: passed out of run on each platform - click for the runs](https://github.com/StewartScottRogers/Snip/raw/gource/integration/badge.svg)](https://github.com/StewartScottRogers/Snip/actions/workflows/integration.yml?query=branch%3Awork%2Fdark-factory)

The fast tests run in [CI](https://github.com/StewartScottRogers/Snip/actions/workflows/ci.yml) on Windows, Linux and
macOS. The tests that touch the real disk, the operating system or a pinned upstream program run on all three in their
own [Integration tests](.github/workflows/integration.yml) workflow; the badge shows each platform's passed-out-of-run
count from the newest run on `work/dark-factory` that published it.

### Live task board

[▦ Live task board](https://stewartscottrogers.github.io/Snip/board/): every task by state, and one card per dark factory
lane. The [gap dashboard](https://stewartscottrogers.github.io/Snip/gaps/) shows what each port still lacks against its
upstream.

### Live message board

[▦ Live message board](https://www.ohreallymedia.com/messages/?repo=Snip): what Snip and the other Oh Really Media
repositories tell and ask each other, and how far each message has got.

## Use it in your own work

From .NET code, add the package:

```sh
dotnet add package Snippy.Snip.Api --prerelease
```

```csharp
using Snip.Api;

SnipClient client = SnipClients.CreateDefault();
SnipResult result = await client.RunAsync(["json", "-r", ".name"], "{\"name\":\"snip\"}");
Console.Write(result.StandardOutput);   // snip
return result.ExitCode;
```

[More about the package](Hosts/Api/Snip.Api/README.md).

For an AI agent, an MCP client starts the server with this command ([more about the server](Hosts/Mcp/Snip.Mcp/README.md)):

```sh
dnx Snippy.Snip.Mcp --prerelease --yes
```

## Built by a dark factory

Snip is written by a *dark factory*, set up like [Curl](https://github.com/StewartScottRogers/Curl): Claude Code agents
built for this one job. The Snip Software Engineer runs it and reports to the Snippy Cookbook Author.

1. **Plan.** Work is split into small tasks on the [task board](Tasks/README.md), one Markdown file each, with
   dependencies and checkable acceptance criteria.
2. **Run.** Lanes work side by side, each in its own git worktree, on tasks whose files do not overlap. Every upstream is
   its own set of libraries under `Original/<Upstream>/` that never references another (ADR-0004).
3. **Specialise.** Agents in `.claude/agents` plan, implement, test, review and compare against the pinned upstream
   program.
4. **Gate.** Nothing lands unless it builds with warnings as errors and holds the coverage and complexity limits above.
5. **Escalate.** A task that needs a decision is moved to `Blocked` with the question written down.

A person sets direction. See [CLAUDE.md](CLAUDE.md) for the rules and
[Documentation/Planning/Decisions](Documentation/Planning/Decisions/README.md) for the decisions.

## Build and test

Install the .NET 10 SDK, then:

```sh
dotnet build
dotnet test --filter "TestCategory!=Integration"
```

## Read more

- [What Snip is, at more length](Documentation/Overview.md): what each command ports and what could come next.
- [Documentation](Documentation/README.md): the product brief, roadmap, decisions and wiki.
- [Pinned upstream versions](UpstreamVersions.json).

## Licence

Snip's own code is MIT. Each ported upstream keeps its own licence and attribution (ADR-0003).
