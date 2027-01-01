# Download and install

Snip is one .NET command line for files and data, `snip`, being ported to C# on .NET 10 from
ten upstream tools: `snip find` (fd), `search` (ripgrep), `fuzzy` (fzf), `duplicates` (duff),
`disk` (gdu), `list` (eza), `view` (bat), `csv` (csvkit), `json` (jq) and `data` (Miller), and it has `diff` (GNU diff).
It ships as one native executable per platform, named `snip` (`snip.exe` on Windows), with no
.NET runtime to install, and as three NuGet packages. Every file is built by the
[Release workflow](.github/workflows/release.yml) and attached to a
[GitHub release](https://github.com/StewartScottRogers/Snip/releases) with a `SHA256SUMS` file.

> **Status:** early. Every subcommand runs its port, some with parts still missing; a missing part says so,
> mostly with `not yet ported` and exit code 2. `snip --ai-help <command>` lists what each one takes. The MCP
> server `snip-mcp` serves the same subcommands, but only to read: no call writes a file or starts a program.

## Supported platforms

Current version: **[the latest build](https://github.com/StewartScottRogers/Snip/releases/tag/preview)**, a pre-release rebuilt from `master` after merges, one build at a time, so these links always give the newest finished build. Numbered releases, when there are any, are listed on the [releases page](https://github.com/StewartScottRogers/Snip/releases).

| Platform | Processor | Package |
| --- | --- | --- |
| Windows | x64 | [snip-win-x64.zip](https://github.com/StewartScottRogers/Snip/releases/download/preview/snip-win-x64.zip) |
| Windows | Arm64 | [snip-win-arm64.zip](https://github.com/StewartScottRogers/Snip/releases/download/preview/snip-win-arm64.zip) |
| Linux | x64 | [snip-linux-x64.tar.gz](https://github.com/StewartScottRogers/Snip/releases/download/preview/snip-linux-x64.tar.gz) |
| Linux | Arm64 | [snip-linux-arm64.tar.gz](https://github.com/StewartScottRogers/Snip/releases/download/preview/snip-linux-arm64.tar.gz) |
| macOS | Apple silicon | [snip-osx-arm64.tar.gz](https://github.com/StewartScottRogers/Snip/releases/download/preview/snip-osx-arm64.tar.gz) |
| macOS | Intel | [snip-osx-x64.tar.gz](https://github.com/StewartScottRogers/Snip/releases/download/preview/snip-osx-x64.tar.gz) |

A macOS file can be missing from the latest build when GitHub had no Mac to build it on; its link then
answers "not found", the [release page](https://github.com/StewartScottRogers/Snip/releases/tag/preview) names it, and the
next merge tries again. A missing `Snippy.Snip` or `Snippy.Snip.Mcp` macOS package affects only Macs.

Checksums: [SHA256SUMS](https://github.com/StewartScottRogers/Snip/releases/download/preview/SHA256SUMS).
Linux packages are built on Ubuntu 22.04 and need glibc 2.35 or newer (Ubuntu 22.04, Debian 12 and later). Alpine and other musl-based distributions are not supported yet. Windows and macOS versions follow the [.NET 10 supported OS list](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md).

## Install with one command

The install scripts pick the right archive for the machine from the `preview` release, check
its SHA-256 against `SHA256SUMS`, and put `snip` in a directory of its own.

**Linux and macOS** - installs to `~/.snip/bin`:

```sh
curl -fsSL https://raw.githubusercontent.com/StewartScottRogers/Snip/master/install.sh | sh
```

Pick a release or directory with `SNIP_VERSION=v0.1.0` or `SNIP_INSTALL_DIR=/usr/local/bin`
in front of `sh`.

**Windows (PowerShell)** - installs to `%LOCALAPPDATA%\Programs\snip\bin`:

```powershell
irm https://raw.githubusercontent.com/StewartScottRogers/Snip/master/install.ps1 | iex
```

To pass options, download it first: `.\install.ps1 -Version v0.1.0 -AddToPath`.

## Install by hand

### Windows

1. Download the `.zip` for your processor from the table above.
2. Right-click it, **Properties**, tick **Unblock**, **OK**.
3. Extract `snip.exe` to a folder of your choice, e.g. `C:\Tools\snip`, and add it to PATH.
4. Check it: `C:\Tools\snip\snip.exe --version`.

### Linux

```sh
tar -xzf snip-linux-x64.tar.gz snip
mkdir -p ~/.snip/bin && mv snip ~/.snip/bin/
```

### macOS

```sh
tar -xzf snip-osx-arm64.tar.gz snip
xattr -d com.apple.quarantine snip 2>/dev/null || true   # the binary is not notarised
mkdir -p ~/.snip/bin && mv snip ~/.snip/bin/
```

Then add `export PATH="$HOME/.snip/bin:$PATH"` to `~/.bashrc`, `~/.zshrc` or your shell's profile.

## Snippy.Snip: snip as a .NET tool

With the .NET 10 SDK you can run the same `snip` as the tool package `Snippy.Snip`: a tool
package plus one package per platform (the six in the table above), native AOT on Linux and
macOS and managed on Windows, so that the Windows install is a real `snip.exe` and not a batch
file that would parse its arguments again. All seven are attached to each release. Numbered
releases also push them to nuget.org; the rolling `preview` never does. From a folder holding
all seven `.nupkg` files of the `preview` release:

```sh
dnx Snippy.Snip --yes --prerelease --add-source ./folder-with-the-packages -- --help
```

In PowerShell write the separator as `'--'`: PowerShell takes a bare `--` for itself. Or install
it as the command `snip`:

```sh
dotnet tool install -g Snippy.Snip --prerelease --add-source ./folder-with-the-packages
```

## Snippy.Snip.Api: snip commands in-process from .NET

`Snippy.Snip.Api` runs snip's commands in-process from .NET code and test suites, returning the
exit code, standard output and standard error as values
([Hosts/Api/Snip.Api/README.md](Hosts/Api/Snip.Api/README.md)). It answers exactly as the
command line does, and writes files where the command line would. Its
`Snippy.Snip.Api.<version>.nupkg` is attached to each release and is platform-neutral. To use
the `preview` build, download it into a folder and use the folder as a package source:

```sh
dotnet add package Snippy.Snip.Api --prerelease --source ./folder-with-the-nupkg
```

## Snippy.Snip.Mcp: the MCP server snip-mcp

`snip-mcp` is Snip's MCP server for AI agents (standard input and output): one tool per
subcommand, such as `snip_find`. A tool whose subcommand is not ported yet says so. Its
seven packages (the tool package `Snippy.Snip.Mcp` and one native package per platform,
`Snippy.Snip.Mcp.<platform>`) are attached to each
release. Client configuration: [MCP setup](https://stewartscottrogers.github.io/Snip/mcp/).

```sh
dotnet tool install --global --add-source ./folder-with-the-packages Snippy.Snip.Mcp --prerelease
snip-mcp
```

## Verify a download

Every archive, `.nupkg`, `.snupkg` and native debug-symbol asset is listed in the release's `SHA256SUMS`:

- **Linux:** `sha256sum --check --ignore-missing SHA256SUMS`
- **macOS:** `shasum -a 256 --check --ignore-missing SHA256SUMS`
- **Windows (PowerShell):** `(Get-FileHash .\snip-win-x64.zip).Hash` and compare it with the file's line in `SHA256SUMS`.

## Uninstall

Delete the binary: `rm ~/.snip/bin/snip`, or
`Remove-Item "$env:LOCALAPPDATA\Programs\snip" -Recurse` on Windows, and remove the PATH entry
if you added one. A .NET tool install goes with `dotnet tool uninstall -g Snippy.Snip`.

## Build it yourself

With the .NET 10 SDK and the platform's native toolchain (Visual Studio's C++ workload
on Windows, `clang` and `zlib1g-dev` on Linux, Xcode command-line tools on macOS):

```sh
dotnet publish Hosts/Snip/Snip.Console -c Release -r linux-x64 -o publish
```

Replace `linux-x64` with any identifier from the table. Native AOT only builds for the
operating system it runs on.

## For AI agents: resources.json

Every build of the rolling `preview` release (and every numbered release) carries
`resources.json` at `https://github.com/StewartScottRogers/Snip/releases/download/preview/resources.json`.
It lists every other file in the release; it is made from the files actually attached, and the
release run fails if it disagrees with them. See also [llms.txt](llms.txt).

`resources.json` is UTF-8 JSON with `schema` (1), `name`, `version`, `commit`, `release` (the
release page URL) and `resources`, one entry per file with `name`, `kind`, `platform`, `file`,
`url`, `sha256`, `size` (bytes), `use` (one line on how to run or reference it) and `docs`.
`kind` is `cli` (a snip archive), `dotnet-tool` (a Snippy.Snip package), `mcp-server` (a
Snippy.Snip.Mcp package), `dotnet-library` (Snippy.Snip.Api), `symbol-package` (a `.snupkg`),
`debug-symbols` (the native symbols of one native AOT binary, see
[Debugging and Native AOT](Documentation/Wiki/Debugging-and-Native-AOT.md)) or `checksums` (`SHA256SUMS`);
`platform` is a runtime identifier from the table above or `any`. The release also carries
`ai-help.md` (kind `ai-help`), what `snip --ai-help all` prints. The generator,
`.github/release/New-ResourcesJson.ps1`, documents the same fields.
