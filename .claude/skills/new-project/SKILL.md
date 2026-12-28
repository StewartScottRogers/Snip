---
name: new-project
description: Add a new C# project (and its matching test project) to the Snip solution following repository conventions - a part library for one upstream port, a shared layer, a command-line piece, or a host. Use when asked to create, scaffold, or add a project, library, console app, or test project to the solution.
---
# Add a project to the Snip solution

Every project sits on disk at the path of its `Snip.slnx` solution folder, its full name kept
as its own folder (root `CLAUDE.md`, "Repository layout and naming"):

```
Hosts/Snip/        Snip.Console (+ .UnitTests)
Hosts/Api/         Snip.Api, Snip.Api.UnitLibrary (+ Snip.Api.UnitTests)
Hosts/Mcp/         Snip.Mcp, Snip.Mcp.UnitLibrary, Snip.Mcp.Protocol.UnitLibrary (+ tests)
CommandLine/       Abstractions, Cli, Output, Composition
Shared/            Cancellation, Decompression, Globset, Ignore, Walk - used by several ports
Original/<Upstream>/  Snip.<Upstream>.UnitLibrary (the command) + Snip.<Upstream>.<Part>.UnitLibrary
Conformance/Harness   the differential harness
```

For example `Original/Fd/Snip.Fd.Filters.UnitLibrary`, `Shared/Walk/Snip.Walk.UnitLibrary`,
`CommandLine/Cli/Snip.Cli.UnitLibrary`. A project and its tests share one folder. There is no
`src/` and no `tests/` - do not create them.

`<Upstream>` is the folder name from the root `CLAUDE.md` command table: `Fd`, `Ripgrep`, `Fzf`,
`Duff`, `Gdu`, `Eza`, `Bat`, `Csvkit`, `Jq`, `Miller`.

## Isolation (ADR-0004) - decide this before you pick a folder

- **One upstream never references another.** A project in `Original/<Upstream>/` references only
  `Snip.<Upstream>.*` projects and the shared layers (`Snip.Command.Abstractions`, `Snip.Output`,
  `Snip.Globset`, `Snip.Ignore`, `Snip.Walk`, `Snip.DotNetRegex`, `Snip.GoRegex`, `Snip.SideEffects`, `Snip.ProgramStart`, `Snip.Decompression`, `Snip.Cancellation`, `Snip.UnixPaths`, `Snip.UserSettings`). `Directory.Build.props`' `VerifyUpstreamIsolation`
  target fails the build otherwise.
- **Outside `Original/`, only `Snip.Composition` and tests reference a port.** Hosts reach the
  ports through `Snip.Composition`.
- Code two ports need goes in a new or existing `Shared/<Area>` library, never in one port that
  the other then references. A new shared layer is its own task: it touches every lane.

## Steps

1. Confirm the name and template.
   - The command of an upstream: `Snip.<Upstream>.UnitLibrary`, holding the `ISnipCommand` and
     wiring the parts.
   - A part of a port: `Snip.<Upstream>.<Part>.UnitLibrary` (`Snip.Fd.Filters`,
     `Snip.Jq.Builtins.Math`, `Snip.Miller.Verbs.Stats`). Split a part out only when two agents
     can build the halves against a fixed interface.
   - A shared layer: `Snip.<Area>.UnitLibrary` under `Shared/<Area>`.
   - A command-line piece: `Snip.<Area>.UnitLibrary` under `CommandLine/<Area>`.
   - Project names start with `Snip.`; package IDs start with `Snippy.` (`Snippy.Fd` for the
     `Original/Fd` libraries, `Snippy.Snip` for the console).
   The template is `classlib` unless it is a host executable (`Snip.Console`, `Snip.Api`,
   `Snip.Mcp`). Ask if unclear.
2. Pick the folder, `<Folder>` below: `Original/<Upstream>` for a port, `Shared/<Area>`,
   `CommandLine/<Area>`, `Hosts/<Host>` or `Conformance/<Part>`.
3. Before any upstream source is read for the new project, the upstream's licence must be
   recorded as confirmed (ADR-0003). Snip.Eza is never written from eza's source.
4. Create the production project in it:
   `dotnet new classlib --name Snip.<Area>.UnitLibrary --output <Folder>/Snip.<Area>.UnitLibrary --framework net10.0`
5. Create the matching test project beside it:
   `dotnet new mstest --name Snip.<Area>.UnitTests --output <Folder>/Snip.<Area>.UnitTests --framework net10.0`
6. Add both to the solution in the solution folder of the same path:
   `dotnet sln Snip.slnx add --solution-folder <Folder> <Folder>/Snip.<Area>.UnitLibrary <Folder>/Snip.<Area>.UnitTests`.
   `Snip.slnx` is `merge=union`: keep each `<Project>` on its own line.
7. Reference production from test:
   `dotnet add <Folder>/Snip.<Area>.UnitTests reference <Folder>/Snip.<Area>.UnitLibrary`
8. Add only the references the isolation rule allows. For a part of a port, usually the
   contracts and nothing else horizontal:
   `dotnet add <Folder>/Snip.<Upstream>.<Part>.UnitLibrary reference CommandLine/Abstractions/Snip.Command.Abstractions.UnitLibrary`
   and, from `Snip.<Upstream>.UnitLibrary`, a reference to the new part. A new upstream command
   is registered with one line in `CommandLine/Composition/Snip.Composition.UnitLibrary/CommandCatalogue.cs`,
   `new DeferredSnipCommand("<name>", () => new <Upstream>Command()),`, so its library is loaded only when used (ADR-0522).
   Check each written `ProjectReference`: its relative path counts `..\` from the new project's
   own folder (`..\..\..\CommandLine\...` from `Original/<Upstream>/<Project>`).
9. Strip any `Version` attributes and settings duplicated by `Directory.Build.props` /
   `Directory.Packages.props` at the root. The only package is MSTest, for tests.
10. Add `<Folder>/Snip.<Area>.UnitLibrary/CLAUDE.md` (at most 8,192 characters) with a short
    purpose statement and any project-specific rules.
11. Leave ahead-of-time compilation alone. `Directory.Build.props` sets `IsAotCompatible` for
    every project that is not `*.UnitTests` or `*.IntegrationTests`, and its
    `VerifyAotCompatibility` target fails the build if a project overrides it, so a new project
    is AOT-checked the moment it exists. Never add `IsAotCompatible` or `PublishAot` to a new
    csproj, and never set `IsAotCompatible` on a test project - MSTest finds tests by reflection
    and the AOT analyzers forbid it.
12. Run `dotnet build` and `dotnet test --filter "TestCategory!=Integration"`; both must pass
    before finishing.

## Add an IntegrationTests project when an area first needs one

Integration tests - tests that touch something real outside the process: the disk beyond a
temporary directory the test creates and deletes, a child process such as a pinned upstream
binary (every differential test), or the OS - live only in `Snip.<Area>.IntegrationTests`, never
in `Snip.<Area>.UnitTests`. Every test in it carries `[TestCategory("Integration")]`;
`Directory.Build.props` fails the build when that rule is broken.

1. Create `<Folder>/Snip.<Area>.IntegrationTests/Snip.<Area>.IntegrationTests.csproj` in the same
   shape as the area's `.UnitTests` csproj: the MSTest `PackageReference` with no version, the
   `Using` for `Microsoft.VisualStudio.TestTools.UnitTesting`, and one `ProjectReference` to
   `Snip.<Area>.UnitLibrary`. Reference the area's `.UnitTests` project only to share its test
   doubles, and `Conformance/Harness/Snip.Conformance.UnitLibrary` for differential tests.
2. Give it no `MSTestSettings.cs` of its own: `Directory.Build.props` links the root one into
   every `*.UnitTests` and `*.IntegrationTests` project, and a copy is `error CS0579`.
3. Add `<InternalsVisibleTo Include="Snip.<Area>.IntegrationTests" />` to the library's csproj
   only when the tests use its internals.
4. Add it to `Snip.slnx` in the area's own solution folder, before the library there:
   `dotnet sln Snip.slnx add --solution-folder <Folder> <Folder>/Snip.<Area>.IntegrationTests`.
   It sorts immediately before `Snip.<Area>.UnitLibrary` (for `Snip.Console`, before
   `Snip.Console.UnitTests`).
5. Run `dotnet build` and `dotnet test <Folder>/Snip.<Area>.IntegrationTests --filter "TestCategory=Integration"`.
