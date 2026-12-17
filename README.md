# Snip

## What Snip is

Snip is one .NET command line for files and data, written in C# on .NET 10 and the .NET base class
library. Each subcommand ports an established open-source utility and behaves like it: the same
options, the same output bytes, the same exit codes.

Snip is the tool the **Snippy** cookbook (https://snippy.ohreallymedia.com/) teaches, from
[Oh Really Media](https://www.ohreallymedia.com/). Its sibling is Surly, which teaches surl and Curl.

> **Status: just started.** The solution, hosts and tooling exist; no subcommand is ported yet.
> Every subcommand currently answers `not yet ported` with exit code 2. The first milestone is
> `snip find` end to end (ADR-0005).

| Command | Ports | Upstream | Library package |
| --- | --- | --- | --- |
| `snip find` | fd | [sharkdp/fd](https://github.com/sharkdp/fd) | `Snippy.Fd` |
| `snip search` | ripgrep | [BurntSushi/ripgrep](https://github.com/BurntSushi/ripgrep) | `Snippy.Ripgrep` |
| `snip fuzzy` | fzf | [junegunn/fzf](https://github.com/junegunn/fzf) | `Snippy.Fzf` |
| `snip duplicates` | duff | [elmindreda/duff](https://github.com/elmindreda/duff) | `Snippy.Duff` |
| `snip disk` | gdu | [dundee/gdu](https://github.com/dundee/gdu) | `Snippy.Gdu` |
| `snip list` | eza | [eza-community/eza](https://github.com/eza-community/eza) | `Snippy.Eza` |
| `snip view` | bat | [sharkdp/bat](https://github.com/sharkdp/bat) | `Snippy.Bat` |
| `snip csv` | csvkit | [wireservice/csvkit](https://github.com/wireservice/csvkit) | `Snippy.Csvkit` |
| `snip json` | jq | [jqlang/jq](https://github.com/jqlang/jq) | `Snippy.Jq` |
| `snip data` | Miller | [johnkerl/miller](https://github.com/johnkerl/miller) | `Snippy.Miller` |

The versions each port is measured against are pinned in [`UpstreamVersions.json`](UpstreamVersions.json).

## Three ways in

| Resource | What it is | Package |
| --- | --- | --- |
| `snip` | The command line, one native executable per platform | `Snippy.Snip` (.NET tool) |
| `Snip.Api` | Run Snip commands in-process from .NET code and tests | `Snippy.Snip.Api` |
| `snip-mcp` | MCP server for AI agents (not yet implemented) | `Snippy.Snip.Mcp` |

## Build

```sh
dotnet build
dotnet test --filter "TestCategory!=Integration"
```

## How it is built

Snip is developed by a dark factory of parallel Claude Code lanes, set up like
[Curl](https://github.com/StewartScottRogers/Curl). Every upstream is its own set of C# libraries
under `Original/<Upstream>/` that never references another upstream (ADR-0004), so many lanes work at
once. See [CLAUDE.md](CLAUDE.md) for the rules and
[Documentation/Planning/Decisions](Documentation/Planning/Decisions/README.md) for the decisions.

## Licence

Snip's own code is MIT. Each ported upstream keeps its own licence and attribution (ADR-0003).
