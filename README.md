# Snip

> **Snip: cut what you need out of files and data, and leave the rest as it was.**

<a href="https://stewartscottrogers.github.io/Snip/" target="_blank"><img src="https://github.com/StewartScottRogers/Snip/raw/gource/gource.gif" alt="Gource animation of Snip's commit history across every branch - click to watch in 4K, full screen" width="800"></a>

### [▶ Watch in 4K, full screen](https://stewartscottrogers.github.io/Snip/)

*Every commit on every branch, human and AI, drawn by [Gource](https://gource.io) at
3840 × 2160 and re-rendered after new commits, at most every three hours. The viewer plays
the best quality your screen can show (4K or HD), with a 4K MP4 and a 4K still to
download. Ctrl-click (⌘-click on a Mac) to open it in its own tab.*

### Code coverage

[![Code coverage: lines and branches covered across every production library - click for the full report](https://github.com/StewartScottRogers/Snip/raw/gource/coverage/badge.svg)](https://stewartscottrogers.github.io/Snip/coverage/)

*Every production library is held to 100% line and branch coverage, cyclomatic complexity
of at most 10 and a CRAP score of at most 30. The [full report](https://stewartscottrogers.github.io/Snip/coverage/)
shows each library against those gates and every member that misses one. It is measured on
Windows and regenerated on the same schedule as the video above.*

### Integration tests

[![Integration tests: passed out of run on each platform - click for the runs](https://github.com/StewartScottRogers/Snip/raw/gource/integration/badge.svg)](https://github.com/StewartScottRogers/Snip/actions/workflows/integration.yml?query=branch%3Awork%2Fdark-factory)

*The tests marked `TestCategory("Integration")` touch the real disk, the OS or a pinned upstream
binary. They run in CI on Windows, Linux and macOS in their own
[Integration tests](.github/workflows/integration.yml) workflow, beside the fast tests' CI. The
badge shows each platform's passed-out-of-run count from the newest run on `work/dark-factory` that has published it.*

### [▦ Live task board](https://stewartscottrogers.github.io/Snip/board/)

*The [live task board](https://stewartscottrogers.github.io/Snip/board/) shows every task by state
and one card per dark factory lane, and refreshes itself every few minutes. The
[gap dashboard](https://stewartscottrogers.github.io/Snip/gaps/) shows what each port still lacks
against its pinned upstream.*

### [▦ Live message board](https://www.ohreallymedia.com/messages/?repo=Snip)

*The [live message board](https://www.ohreallymedia.com/messages/?repo=Snip) shows what Snip and the other Oh Really Media repositories tell and ask each other, and how far each message has got. It refreshes itself every few minutes.*

## What Snip is

**Snip cuts what you need out of files and data, and leaves the rest as it was.**

Every day you go looking for something small in something large: one file in a deep folder tree,
one line in a long log, one value in a heavy JSON document, a few columns in a wide spreadsheet.
Snip is a single command line, written in C# on .NET 10, for making that cut cleanly. Point it at
a folder, a file or a stream of data, and it snips out exactly the part you asked for. The source
is never changed, split or sent anywhere: Snip reads, cuts and prints, and it never touches the
network.

Snip doesn't invent a new way of doing this. Each subcommand ports a tool people already trust,
with the same options, the same output bytes and the same exit codes, so a script can't tell the
difference:

- **Find it:** `snip find` (fd), `snip search` (ripgrep), `snip fuzzy` (fzf)
- **See it:** `snip list` (eza), `snip view` (bat), `snip disk` (gdu), `snip duplicates` (duff)
- **Reshape it:** `snip csv` (csvkit), `snip json` (jq), `snip data` (Miller)
- **Compare it:** `snip diff` (GNU diff): two files or two folders, in the normal, context or unified format, side by side, or as an editor script

The same snips are there for people at a terminal, for .NET code through `Snip.Api`, and for AI
agents through the `snip-mcp` server.

**What Snip could snip next.** Anything that holds what you need inside something larger is a
candidate, so long as the cut is local and the source is left as it was:

- **More formats:** YAML, TOML, XML and HTML, cut by query the way `snip json` cuts JSON
- **Archives:** the files inside a zip or tar, listed and read without unpacking them all
- **More of diff:** GNU diff's remaining options, `-l`, `--no-dereference` and `--speed-large-files`
- **Code:** the functions, symbols or line counts inside a source tree
- **Bytes:** the exact range of a binary file, shown as hex

Each new snip would follow the same rules: port a trusted tool, match it byte for byte, keep the
source untouched, and stay off the network, which is the job of Snip's sibling, Surly.

Snip is the tool the **Snippy** cookbook (https://snippy.ohreallymedia.com/) teaches, from
[Oh Really Media](https://www.ohreallymedia.com/). Its sibling is Surly, which teaches surl and Curl.

> **Status: early.** Every subcommand runs its port, some with parts still missing. A missing part says so,
> mostly with `not yet ported` and exit code 2; `snip --ai-help <command>` lists what each one takes.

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
| `snip diff` | GNU diff | [GNU diffutils](https://www.gnu.org/software/diffutils/), independently implemented: its source is not used | `Snippy.Diff` |

The versions each port is measured against are pinned in [`UpstreamVersions.json`](UpstreamVersions.json).

## Three ways in

| Resource | What it is | Package |
| --- | --- | --- |
| `snip` | The command line, one native executable per platform | `Snippy.Snip` (.NET tool) |
| `Snip.Api` | Run Snip commands in-process from .NET code and tests | `Snippy.Snip.Api` |
| `snip-mcp` | MCP server for AI agents | `Snippy.Snip.Mcp` |

## Build

```sh
dotnet build
dotnet test --filter "TestCategory!=Integration"
```

## For AI agents

Start from one address and find everything:

- [`llms.txt`](https://stewartscottrogers.github.io/Snip/llms.txt): a short map of every resource, for a language model.
- [`resources.json`](https://github.com/StewartScottRogers/Snip/releases/download/preview/resources.json): every file in the release with `url`, `sha256`, `size`, `kind`, `platform` and how to use it. Pick by `kind` and `platform`.
- [MCP setup](https://stewartscottrogers.github.io/Snip/mcp/): configuration for each MCP client. `snip-mcp` serves one tool per subcommand over stdio.
- `snip --ai-help`: Markdown help for agents, built into the binary. It lists each subcommand with its upstream and whether it is ported yet.

```sh
snip --ai-help        # lists the subcommands and which are ported
snip --ai-help find   # one subcommand, as Markdown
```

## Built by a dark factory

Snip is being written by a *dark factory*, set up like
[Curl](https://github.com/StewartScottRogers/Curl): an unattended production line of Claude Code
agents built for this one job, porting ten utilities, not a general-purpose coding bot.

1. **Plan.** The work is decomposed into small tasks on the [task board](Tasks/README.md),
   one Markdown file per task, each with dependencies and checkable acceptance criteria.
2. **Run.** `RunDarkFactory.cmd` runs several lanes at once, each in its own git worktree. Each
   lane takes the next ready task whose files no other lane is touching and hands it to a headless
   Claude Code run that is not allowed to ask a question. Every upstream is its own set of
   libraries under `Original/<Upstream>/` that never references another (ADR-0004), so lanes
   rarely collide.
3. **Specialise.** Each run uses agents shaped for a Snip port, in `.claude/agents`: a port
   architect and implementer, a test writer, a build fixer, a code reviewer, a coverage auditor,
   and a conformance auditor that checks options, exit codes and output bytes against the pinned
   upstream binary.
4. **Gate.** Nothing lands unless it builds with warnings as errors and holds every library to
   100% line and branch coverage, cyclomatic complexity of at most 10 and a CRAP score of at
   most 30.
5. **Escalate.** Anything that needs a human decision is moved to `Blocked` with the question
   written down, and the shift sounds an alarm until someone answers it.

The lights stay off; a person sets direction and answers blocked questions. See
[CLAUDE.md](CLAUDE.md) for the rules and
[Documentation/Planning/Decisions](Documentation/Planning/Decisions/README.md) for the decisions.

## Licence

Snip's own code is MIT. Each ported upstream keeps its own licence and attribution (ADR-0003).
