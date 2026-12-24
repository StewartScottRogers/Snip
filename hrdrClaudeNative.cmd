@echo off
REM  Pull this repository's changes first (Messages\README.md), then start this file again, because the
REM  pull may have replaced it. The brackets make cmd read all of it before the pull. It never stops the launch.
if defined MESSAGES_PULLED goto :messages_pulled
setlocal DisableDelayedExpansion
set "MESSAGES_PULLED=1"
where git >nul 2>nul && if exist "%~dp0Messages\messages.sh" (
    git -C "%~dp0." -c "alias.messages=!sh Messages/messages.sh" messages pull
    call "%~f0" %*
    exit /b
)
endlocal
:messages_pulled
set "MESSAGES_PULLED="
setlocal EnableDelayedExpansion

REM  Anchor to this script's own folder so every step runs relative to where the
REM  .cmd lives, not the caller's current directory (%~dp0 is that folder, with a
REM  trailing backslash). This makes the launched herdr server and all path
REM  detection deterministic no matter where the script is invoked from.
cd /d "%~dp0"

REM =============================================================================
REM  hrdrClaudeNative.cmd  --  one-file portable Claude-in-herdr dev bootstrap
REM =============================================================================
REM
REM  WHAT THIS IS
REM  ------------
REM  A single, self-contained batch file. Email it to yourself, run it on a bare
REM  Windows machine, and in one execution it stands up a working dev environment
REM  for the Snip project -- no other files required.
REM
REM  It performs these steps, each a no-op if already satisfied:
REM
REM      [1/9] Ensure git            (installs if missing, and GitHub's gh)
REM      [2/9] Ensure Node.js / npm  (installs or updates the LTS release)
REM      [3/9] Ensure Claude Code    (installs/updates via npm)
REM      [4/9] Ensure ByteRover MCP  (installs/updates brv, registers it with Claude)
REM      [5/9] Ensure herdr          (installs/updates the terminal multiplexer)
REM      [6/9] Clone / update repo   (into %USERPROFILE%\Snip)
REM      [7/9] Ensure .NET 10 SDK    (installs/updates via winget, restores NuGet packages)
REM      [8/9] Ensure herdr server   (starts a compatible one if needed)
REM      [9/9] Launch Claude         (as a tracked pane anchored to the repo)
REM
REM  Claude shows up as a tracked "Claude" pane in herdr's sidebar; its live state
REM  (idle / working / blocked) is reported by herdr's native Claude integration
REM  hook. Step [5/9] guarantees both the "claude" and "copilot" integration hooks
REM  are installed, running each install unless status confirms it already is.
REM
REM  WHERE IT RUNS THE REPO FROM
REM  ---------------------------
REM  * Launched from inside ANY git checkout -> uses that checkout as-is, whatever
REM    repository it belongs to. No path in this file is hard-coded.
REM  * Launched from anywhere else (e.g. Downloads) -> clones a fresh copy into
REM    %USERPROFILE%\Snip.
REM
REM  WHICH FOLDERS CLAUDE MAY USE
REM  ----------------------------
REM  The checkout, and every folder beside it named after it plus a dot (for a
REM  checkout called Snip: Snip.lanes, Snip.logs and so on). They are looked up on
REM  every launch, so a new one is included the next time Claude is started.
REM  Snip.scratch, the folder for Claude's test files, is made first if it is missing.
REM
REM  REQUIREMENTS ON A BARE MACHINE
REM  ------------------------------
REM  * Windows 10 1809+ or Windows 11, and an internet connection. Nothing else has
REM    to be installed first: this script downloads every program it uses, and npm
REM    downloads every Node.js library those programs use.
REM  * winget (ships with Windows) is tried first for git and Node.js; its installs
REM    may raise a UAC prompt. Without winget, or when it fails, git is downloaded
REM    from github.com/git-for-windows and Node.js from nodejs.org, which needs no
REM    administrator rights. The .NET 10 SDK comes from winget only; without it the
REM    script warns and still starts Claude.
REM  * The repo is public, so cloning needs no credentials.
REM  * Claude Code will ask you to sign in on first run -- that cannot be baked in.
REM
REM  CUSTOMISING THE MODEL
REM  ---------------------
REM      setx CLAUDE_MODEL "claude-opus-5-5"
REM  (default below is "opus", a moving alias Claude Code resolves to the newest
REM   Opus release at launch -- today Opus 5.5 -- so this script does not go stale
REM   when a better model ships. Set CLAUDE_MODEL to pin an exact id instead.)
REM
REM  IMPLEMENTATION NOTE
REM  -------------------
REM  Batch has no exceptions, so every fatal condition sets ERRMSG and jumps to the
REM  ":die" handler at the bottom, which prints the message, keeps the window open
REM  (so a double-click user can read it), and exits with code 1.
REM =============================================================================


REM -----------------------------------------------------------------------------
REM  Configuration
REM -----------------------------------------------------------------------------
if not defined CLAUDE_MODEL set "CLAUDE_MODEL=opus"
REM  How long Claude waits for an MCP server to start, in milliseconds. ByteRover's
REM  "brv mcp" (step 4) takes about 20s to answer, more on a busy machine, past
REM  Claude's 30s default; step 9 forwards this into Claude's pane.
if not defined MCP_TIMEOUT set "MCP_TIMEOUT=90000"
set "REPO_URL=https://github.com/StewartScottRogers/Snip.git"
set "DEFAULT_REPO_DIR=%USERPROFILE%\Snip"
REM  The herdr workspace Claude always opens in. Step 9 reuses the workspace with
REM  this label, or creates it when none exists yet.
set "HERDR_WORKSPACE_LABEL=Snip"

REM  Decide which checkout to use. %~dp0 is the folder this script lives in (with a
REM  trailing backslash, which we strip so the path quotes cleanly later). If that
REM  folder is any git checkout we use it in place -- nothing here is tied to one
REM  project -- otherwise we fall back to the clone location and clone in step 6.
set "SELF_DIR=%~dp0"
if "%SELF_DIR:~-1%"=="\" set "SELF_DIR=%SELF_DIR:~0,-1%"
set "REPO_DIR=%DEFAULT_REPO_DIR%"
if exist "%SELF_DIR%\.git" set "REPO_DIR=%SELF_DIR%"

REM  winget is our installer for git and Node.js. Locate it once; a blank WINGET
REM  means "not available": both are then downloaded directly. It also installs .NET.
set "WINGET="
where winget >nul 2>nul && set "WINGET=winget"


REM -----------------------------------------------------------------------------
REM  [1/9]  Ensure git  (needed to clone the repo, and by Claude Code)
REM -----------------------------------------------------------------------------
REM  Claude Code runs git by name and uses the bash.exe that comes with it.
REM  Missing -> install: winget first, then a download from git-for-windows.
echo [1/9] Checking for git ...
set "GIT_PORTABLE_DIR=%LOCALAPPDATA%\Programs\git-portable"
call :find_git
if defined GIT goto :git_ready

echo       git not found - installing ...
if defined WINGET call winget install -e --id Git.Git --silent --accept-package-agreements --accept-source-agreements
call :find_git
if defined GIT goto :git_ready
echo       winget did not provide git - downloading it from github.com/git-for-windows ...
call :portable_git
call :find_git

:git_ready
if not defined GIT (
    set "ERRMSG=git could not be installed or located. Install Git for Windows from git-scm.com, then retry."
    goto :die
)
set "GIT_VERSION="
for /f "delims=" %%V in ('call "%GIT%" --version 2^>nul') do set "GIT_VERSION=%%V"
if not defined GIT_VERSION (
    set "ERRMSG=git was found but does not run. Reinstall Git for Windows from git-scm.com, then retry."
    goto :die
)
echo       %GIT_VERSION%

REM  GitHub's gh signs git in to push, and Claude reads test runs with it. Without it Claude still starts.
call :find_gh
if not defined GH if defined WINGET (
    echo       GitHub CLI not found - installing ...
    call winget install -e --id GitHub.cli --silent --accept-package-agreements --accept-source-agreements
    call :find_gh
)
if defined GH echo       GitHub CLI: %GH%
if not defined GH echo       WARNING: GitHub CLI is missing, so Claude cannot push or read test runs. Install it from cli.github.com.


REM -----------------------------------------------------------------------------
REM  [2/9]  Ensure Node.js / npm  (needed to install and run Claude Code)
REM -----------------------------------------------------------------------------
REM  Missing -> install the LTS release: winget first, then a download from
REM             nodejs.org if winget is absent, fails or is refused.
REM  Present -> best-effort update (a failure keeps the version already installed).
REM  Either way the script goes on only once node and npm have both really run.
echo [2/9] Checking for Node.js / npm ...
set "NODE_PORTABLE_DIR=%LOCALAPPDATA%\Programs\nodejs-portable"
call :find_node
if defined NODE goto :node_update

echo       Node.js not found - installing the LTS release ...
if defined WINGET call winget install -e --id OpenJS.NodeJS.LTS --silent --accept-package-agreements --accept-source-agreements
call :find_node
if defined NODE goto :node_ready
echo       winget did not provide Node.js - downloading it from nodejs.org ...
call :portable_node
call :find_node
if defined NODE echo       starting it for the first time - Windows may check it for several minutes, please wait ...
goto :node_ready

:node_update
if /I "%NODE%"=="%NODE_PORTABLE_DIR%\node.exe" (
    echo       updating Node.js ...
    call :portable_node
    goto :node_ready
)
if not defined WINGET goto :node_ready
REM  Only the MSI's Node.js is updated; one from a version manager (nvm, Volta, fnm)
REM  is left at the version chosen there.
if /I not "%NODE%"=="%ProgramFiles%\nodejs\node.exe" goto :node_ready
REM  Compare versions here instead of using "winget upgrade": winget lists an older
REM  release line under its own id (OpenJS.NodeJS.22), which an upgrade of
REM  OpenJS.NodeJS.LTS does not match. Installing the LTS release replaces it.
set "NODE_NEW="
for /f "delims=" %%V in ('powershell -NoProfile -Command "$have = (& $env:NODE --version).TrimStart('v'); $want = @(winget show -e --id OpenJS.NodeJS.LTS --accept-source-agreements --disable-interactivity | Where-Object { $_ -match '\A\S+:\s*\d+\.\d+\.\d+\s*\z' })[0] -replace '\A\S+:\s*'; if ([version]$want -gt [version]$have) { $want.Trim() }" 2^>nul') do set "NODE_NEW=%%V"
if not defined NODE_NEW goto :node_ready
REM  Replacing node.exe while it runs can close the programs using it (other Claude
REM  sessions, MCP servers), so the update then waits for a later launch.
powershell -NoProfile -Command "if (@(Get-Process node -ErrorAction SilentlyContinue | Where-Object { -not $_.Path -or $_.Path -eq $env:NODE }).Count) { exit 1 }"
if errorlevel 1 (
    echo       Node.js is in use - it will be updated to v%NODE_NEW% on a launch when nothing is using it.
    goto :node_ready
)
echo       updating Node.js to v%NODE_NEW% ...
call winget install -e --id OpenJS.NodeJS.LTS --silent --accept-package-agreements --accept-source-agreements
call :find_node

:node_ready
if not defined NODE (
    set "ERRMSG=Node.js could not be installed or located. Install Node.js LTS from nodejs.org, then retry."
    goto :die
)
set "NODE_VERSION="
for /f "delims=" %%V in ('call "%NODE%" --version 2^>nul') do set "NODE_VERSION=%%V"
set "NPM_VERSION="
for /f "delims=" %%V in ('call "%NPM%" --version 2^>nul') do set "NPM_VERSION=%%V"
if not defined NODE_VERSION (
    set "ERRMSG=Node.js was found but does not run. Reinstall Node.js LTS from nodejs.org, then retry."
    goto :die
)
if not defined NPM_VERSION (
    set "ERRMSG=npm was found but does not run. Reinstall Node.js LTS from nodejs.org, then retry."
    goto :die
)
echo       Node.js %NODE_VERSION%, npm %NPM_VERSION%

REM  Put Node and the npm global-bin directory on THIS session's PATH. This matters
REM  twice over: `claude` resolves here, and it also resolves inside the herdr
REM  server (and its panes) that we launch later, because a freshly started server
REM  inherits this console's environment.
set "PATH=%PATH%;%APPDATA%\npm"


REM -----------------------------------------------------------------------------
REM  [3/9]  Ensure Claude Code  (npm global package), then update it
REM -----------------------------------------------------------------------------
REM  Missing  -> install. Present -> best-effort update (an offline failure is
REM  swallowed so the launch still proceeds on the version already installed).
echo [3/9] Checking for Claude Code ...
where claude >nul 2>nul
if not errorlevel 1 goto :claude_update

echo       installing Claude Code via npm ...
call :install_claude
goto :claude_ready

:claude_update
echo       updating Claude Code ...
call claude update 2>nul

:claude_ready
REM  Go on only once Claude Code has really run; an install that is missing one of
REM  its files is installed again.
call :claude_version
if not defined CLAUDE_VERSION (
    echo       Claude Code does not run - installing it again ...
    call :install_claude
    call :claude_version
)
if not defined CLAUDE_VERSION (
    set "ERRMSG=Claude Code could not be installed or does not run. Check your network connection and npm's output above, then retry."
    goto :die
)
echo       Claude Code %CLAUDE_VERSION%


REM -----------------------------------------------------------------------------
REM  [4/9]  Ensure the ByteRover MCP server, update it, register it with Claude
REM -----------------------------------------------------------------------------
REM  ByteRover (npm byterover-cli, command "brv"; the successor of the deprecated
REM  cipher, https://mcpmarket.com/server/cipher) gives Claude a project context
REM  tree over MCP: "brv mcp" serves the brv-query and brv-curate tools. It is
REM  installed into its own folder, not npm's global one: a global install of a
REM  large tree on Windows fails with ENOTEMPTY. Every launch reinstalls @latest,
REM  so it stays current (the first install takes several minutes).
REM
REM  Claude is pointed at node and brv's script by full path, so nothing depends
REM  on PATH. The registration is user-wide and redone on every launch, so it
REM  always names the current install; the old "cipher" registration is removed.
REM  brv's LLM provider is set once with "brv providers connect" (or "brv webui").
REM  Any failure here only warns: Claude still starts.
echo [4/9] Ensuring the ByteRover MCP server ...
set "BRV_DIR=%LOCALAPPDATA%\byterover-cli"
set "BRV_ENTRY=%BRV_DIR%\node_modules\byterover-cli\bin\run.js"
if not exist "%BRV_DIR%" mkdir "%BRV_DIR%"
REM  A quoted bare "npm" makes npm.cmd look for npm in the CURRENT folder, so
REM  call npm by its full path (NPM is just "npm" when it was found on PATH).
set "BRV_NPM=%NPM%"
if /I "%NPM%"=="npm" for /f "delims=" %%N in ('where npm.cmd 2^>nul') do if /I "!BRV_NPM!"=="npm" set "BRV_NPM=%%N"
call "%BRV_NPM%" install --prefix "%BRV_DIR%" byterover-cli@latest --no-audit --no-fund --loglevel=error
if not exist "%BRV_ENTRY%" (
    echo       WARNING: ByteRover could not be installed; Claude will start without it.
    goto :byterover_ready
)
REM  Run it once, so a missing library shows here and not as a dead MCP server.
set "BRV_VERSION="
for /f "delims=" %%V in ('call "%NODE%" "%BRV_ENTRY%" --version 2^>nul') do set "BRV_VERSION=%%V"
if not defined BRV_VERSION (
    echo       WARNING: ByteRover was installed but does not run; Claude will start without it.
    goto :byterover_ready
)
echo       ByteRover %BRV_VERSION%
call claude mcp remove cipher -s user >nul 2>nul
call claude mcp remove byterover -s user >nul 2>nul
call claude mcp add byterover -s user -- "%NODE%" "%BRV_ENTRY%" mcp >nul
if errorlevel 1 echo       WARNING: ByteRover could not be registered with Claude.

:byterover_ready


REM -----------------------------------------------------------------------------
REM  [5/9]  Ensure herdr, update it, and install its Claude integration hook
REM -----------------------------------------------------------------------------
REM  Locate herdr on PATH first, then at its default install location. If missing,
REM  run the official Windows installer (a PowerShell script that drops versioned
REM  binaries under %USERPROFILE%\.herdr and points %LOCALAPPDATA%\Programs\Herdr\
REM  bin at the current one), then probe the known path again.
echo [5/9] Checking for herdr ...
set "HERDR="
where herdr >nul 2>nul && set "HERDR=herdr"
if not defined HERDR if exist "%LOCALAPPDATA%\Programs\Herdr\bin\herdr.exe" set "HERDR=%LOCALAPPDATA%\Programs\Herdr\bin\herdr.exe"
if defined HERDR goto :herdr_ready

echo       herdr not found - installing ...
powershell -ExecutionPolicy Bypass -NoProfile -Command "irm https://herdr.dev/install.ps1 | iex"
where herdr >nul 2>nul && set "HERDR=herdr"
if not defined HERDR if exist "%LOCALAPPDATA%\Programs\Herdr\bin\herdr.exe" set "HERDR=%LOCALAPPDATA%\Programs\Herdr\bin\herdr.exe"

:herdr_ready
if not defined HERDR (
    set "ERRMSG=herdr could not be installed or located. Install it from herdr.dev, or add its bin directory to PATH, then retry."
    goto :die
)

REM  Keep herdr current (best-effort; ignore failures on an offline/pinned box).
echo       updating herdr ...
"%HERDR%" update 2>nul

REM  Guarantee both native integration hooks are installed -- "claude" so the pane
REM  reports Claude's state in the sidebar, and "copilot" alongside it. Each is
REM  ensured idempotently: we install unless `integration status` EXPLICITLY reports
REM  that hook as already installed, so any uncertainty (unreadable status, changed
REM  wording) errs on the side of running the install rather than skipping it. An
REM  already-installed hook that status confirms is left untouched (no needless churn).
call :ensure_integration claude
call :ensure_integration copilot


REM -----------------------------------------------------------------------------
REM  [6/9]  Clone or update the repo  (skipped when using an in-place checkout)
REM -----------------------------------------------------------------------------
REM  We only touch the DEFAULT clone location. If REPO_DIR points at a checkout the
REM  script was launched from, we leave that working tree strictly alone.
echo [6/9] Preparing the repository ...
if /I not "%REPO_DIR%"=="%DEFAULT_REPO_DIR%" goto :repo_ready

if exist "%REPO_DIR%\.git" (
    echo       updating existing checkout ...
    "%GIT%" -C "%REPO_DIR%" pull --ff-only
) else (
    echo       cloning into "%REPO_DIR%" ...
    "%GIT%" clone "%REPO_URL%" "%REPO_DIR%"
    if errorlevel 1 (
        set "ERRMSG=could not clone %REPO_URL%. Check your network connection and retry."
        goto :die
    )
)

:repo_ready
if not exist "%REPO_DIR%\.git" (
    set "ERRMSG=no repo checkout found at %REPO_DIR%."
    goto :die
)

REM  List the messages from the linked repositories (Messages\README.md). This never stops the launch.
REM  Delayed expansion is off for it, because it would swallow the "!" that makes git run its own shell.
setlocal DisableDelayedExpansion
if exist "%REPO_DIR%\Messages\messages.sh" "%GIT%" -C "%REPO_DIR%" -c "alias.messages=!sh Messages/messages.sh" messages check
endlocal


REM -----------------------------------------------------------------------------
REM  [7/9]  Ensure the .NET 10 SDK, update it, and restore the NuGet packages
REM -----------------------------------------------------------------------------
REM  Runs after the repo step because the repo's global.json names the SDK it needs.
REM  A checkout whose global.json does not ask for .NET 10 skips this step. The SDK
REM  installs beside any other .NET version. winget exits non-zero when there is no
REM  update, so its exit code is ignored: "dotnet --version", run in the repo, is
REM  the check, because it fails unless an installed SDK satisfies global.json.
REM  Any failure here only warns: Claude still starts.
echo [7/9] Checking for the .NET 10 SDK ...
findstr /R /C:"version.: *.10\." "%REPO_DIR%\global.json" >nul 2>nul
if errorlevel 1 (
    echo       skipped - this repository's global.json does not ask for .NET 10.
    goto :dotnet_ready
)

set "DOTNET=%ProgramFiles%\dotnet\dotnet.exe"
set "DOTNET_NOLOGO=1"
set "WINGET_VERB=install"
"%DOTNET%" --list-sdks 2>nul | findstr /B /C:"10." >nul && set "WINGET_VERB=upgrade"
if not defined WINGET (
    echo       WARNING: winget is unavailable, so the .NET 10 SDK cannot be installed or updated.
    goto :dotnet_check
)
if "%WINGET_VERB%"=="install" (echo       .NET 10 SDK not found - installing via winget ...) else (echo       updating the .NET 10 SDK ...)
call winget %WINGET_VERB% -e --id Microsoft.DotNet.SDK.10 --source winget --silent --accept-package-agreements --accept-source-agreements

:dotnet_check
REM  Extend PATH for this session, as for git and Node.js above.
where dotnet >nul 2>nul || set "PATH=%PATH%;%ProgramFiles%\dotnet"
set "DOTNET_SDK="
pushd "%REPO_DIR%"
for /f "delims=" %%V in ('dotnet --version 2^>nul') do if not defined DOTNET_SDK set "DOTNET_SDK=%%V"
dotnet --version >nul 2>nul || set "DOTNET_SDK="
if not defined DOTNET_SDK (
    echo       WARNING: no installed .NET SDK satisfies global.json, so this repository will not build.
    echo                Run: winget install -e --id Microsoft.DotNet.SDK.10
    popd
    goto :dotnet_ready
)
echo       using .NET SDK %DOTNET_SDK%; restoring NuGet packages ...
dotnet restore --verbosity quiet
if errorlevel 1 echo       WARNING: the NuGet packages could not be restored. Run "dotnet restore" to see why.
popd

:dotnet_ready


REM -----------------------------------------------------------------------------
REM  [8/9]  Ensure a COMPATIBLE herdr server is running to host the pane
REM -----------------------------------------------------------------------------
REM  A server from an older herdr build still answers "status: running" but also
REM  "private_protocol_compatible: no" (its wire protocol is older than this
REM  client's). Every pane/agent API call against such a server fails with
REM  protocol_mismatch, so we treat "running but not compatible" as not-ready: stop
REM  it here, then fall through to start a fresh one on the current build.
REM
REM  We match private_protocol_compatible specifically, NOT a bare "compatible: yes".
REM  findstr /C: is a substring match and the status output also carries an
REM  "endpoint_compatible:" line, so a bare pattern would match that instead and a
REM  server with a stale private protocol would sail through the check.
echo [8/9] Ensuring a herdr server is running ...
set "SRV_RUNNING="
set "SRV_COMPAT="
"%HERDR%" status server 2>nul | findstr /I /C:"status: running" >nul && set "SRV_RUNNING=1"
"%HERDR%" status server 2>nul | findstr /I /C:"private_protocol_compatible: yes" >nul && set "SRV_COMPAT=1"
if defined SRV_RUNNING if defined SRV_COMPAT goto :server_ready

if defined SRV_RUNNING if not defined SRV_COMPAT (
    echo       restarting outdated herdr server ^(protocol mismatch^) ...
    "%HERDR%" server stop >nul 2>nul
)

echo       starting a herdr session ...
start "herdr" "%HERDR%"
set "STARTED_HERDR=1"

REM  Wait (up to ~20s) for the server to accept API calls. "Ready" means both the
REM  server reports running AND `pane list` returns a pane, i.e. the session is
REM  fully up rather than merely mid-boot.
for /l %%i in (1,1,20) do (
    "%HERDR%" status server 2>nul | findstr /I /C:"status: running" >nul
    if not errorlevel 1 (
        "%HERDR%" pane list 2>nul | findstr /I /C:"pane_id" >nul
        if not errorlevel 1 goto :server_ready
    )
    timeout /t 1 /nobreak >nul 2>&1
)
set "ERRMSG=herdr did not become ready in time."
goto :die


REM -----------------------------------------------------------------------------
REM  [9/9]  Launch Claude as a tracked pane inside herdr
REM -----------------------------------------------------------------------------
:server_ready
echo [9/9] Launching Claude in herdr ...

REM  Choose a friendly, incrementing tab label ("Claude", "Claude 2", ...) by
REM  counting the claude agents herdr already tracks. The agent itself is
REM  identified by detection (herdr's integration hook), not by this label, so the
REM  label is display-only. PowerShell parses herdr's JSON API output for the count.
REM  Every value handed to PowerShell here and below is read from the environment
REM  ($env:HERDR, $env:REPO_DIR, ...) rather than pasted into a quoted string, so a
REM  path or label containing an apostrophe cannot end the string early.
set "CLAUDE_COUNT=0"
for /f "usebackq delims=" %%N in (`powershell -NoProfile -Command "@((& $env:HERDR agent list | ConvertFrom-Json).result.agents | Where-Object { $_.agent -eq 'claude' }).Count"`) do set "CLAUDE_COUNT=%%N"
set /a LABEL_N=CLAUDE_COUNT+1
REM  Put the containing folder's name in the tab caption so Claude tabs opened on
REM  different checkouts/folders are easy to tell apart. %%~nxI is the last path
REM  component of REPO_DIR (the tab's --cwd), i.e. the folder name.
for %%I in ("%REPO_DIR%") do set "REPO_NAME=%%~nxI"
if "%LABEL_N%"=="1" (set "AGENT_LABEL=Claude - %REPO_NAME%") else (set "AGENT_LABEL=Claude %LABEL_N% - %REPO_NAME%")

REM  Create the pane that will host Claude. Newer herdr (protocol 17+) redesigned
REM  the launch flow: `agent start` now attaches to an EXISTING pane by id, and the
REM  cwd/env options moved onto pane/tab creation. So we create a labelled tab
REM  anchored to the repo (with CLAUDE_MODEL forwarded into its environment) and
REM  read the new pane's id out of the JSON response.
REM
REM  The tab always goes into the workspace labelled HERDR_WORKSPACE_LABEL
REM  ("Snip"), never into whichever workspace happens to be focused. If that
REM  workspace does not exist yet it is created, and its own first tab hosts
REM  Claude (renamed to the agent label) so no empty tab is left behind. Either
REM  way the workspace is then focused so Claude is on screen.
set "PANE_ID="
for /f "usebackq delims=" %%P in (`powershell -NoProfile -Command "$ws = @((& $env:HERDR workspace list | ConvertFrom-Json).result.workspaces | Where-Object { $_.label -eq $env:HERDR_WORKSPACE_LABEL })[0]; if ($ws) { $r = (& $env:HERDR tab create --workspace $ws.workspace_id --cwd $env:REPO_DIR --env ('CLAUDE_MODEL=' + $env:CLAUDE_MODEL) --env ('MCP_TIMEOUT=' + $env:MCP_TIMEOUT) --label $env:AGENT_LABEL --focus | ConvertFrom-Json).result } else { $r = (& $env:HERDR workspace create --cwd $env:REPO_DIR --env ('CLAUDE_MODEL=' + $env:CLAUDE_MODEL) --env ('MCP_TIMEOUT=' + $env:MCP_TIMEOUT) --label $env:HERDR_WORKSPACE_LABEL --focus | ConvertFrom-Json).result; & $env:HERDR tab rename $r.tab.tab_id $env:AGENT_LABEL | Out-Null }; & $env:HERDR workspace focus $r.root_pane.workspace_id | Out-Null; $r.root_pane.pane_id"`) do set "PANE_ID=%%P"
if not defined PANE_ID (
    set "ERRMSG=herdr could not create a pane for Claude."
    goto :die
)

REM  Start Claude by TYPING its command into the pane's shell. We deliberately do
REM  not use `agent start --kind claude`: on Windows that spawns the agent via
REM  PowerShell's Start-Process, which cannot execute the npm `claude.cmd` shim
REM  ("%1 is not a valid Win32 application"). Typing the command runs Claude through
REM  the shell exactly as a human would, and herdr's integration hook then detects
REM  it and tracks the pane. These are the flags the old RunClaude.cmd used, now
REM  inlined so no companion file is needed.
REM
REM  wait-output first blocks until the pane's shell prints a prompt (a ">"), so we
REM  do not fire keystrokes into a shell that has not finished starting.
call :build_claude_command
"%HERDR%" pane wait-output "%PANE_ID%" --match ">" --timeout 15000 >nul 2>nul
"%HERDR%" pane send-text "%PANE_ID%" "!CLAUDE_COMMAND!"
"%HERDR%" pane send-keys "%PANE_ID%" Enter
if errorlevel 1 (
    set "ERRMSG=herdr could not launch Claude in the pane."
    goto :die
)


REM -----------------------------------------------------------------------------
REM  Done -- attach this console to the herd, unless we opened a new window for it
REM -----------------------------------------------------------------------------
REM  If we started the server ourselves it came up in its own new window, so there
REM  is nothing to attach here -- just point the user at that window and exit. If a
REM  server was already running, we attach this console to it so Claude is right in
REM  front of the user (detach later with the herdr prefix, Ctrl+B then d).
if defined STARTED_HERDR (
    echo.
    echo %AGENT_LABEL% is running in the new herdr window - switch to it.
    endlocal
    exit /b 0
)
echo.
echo Attaching to the herd ^(detach with the herdr prefix, Ctrl+B then d^) ...
"%HERDR%"
endlocal
exit /b 0


REM -----------------------------------------------------------------------------
REM  Fatal-error handler (reached only via "goto :die" with ERRMSG set)
REM -----------------------------------------------------------------------------
:die
echo.
echo ERROR: %ERRMSG%
echo.
pause
endlocal
exit /b 1


REM -----------------------------------------------------------------------------
REM  :build_claude_command  --  set CLAUDE_COMMAND to the command typed into the pane
REM -----------------------------------------------------------------------------
REM  Adds one --add-dir for each folder beside REPO_DIR named "<its name>.<anything>".
REM  Windows also matches the checkout itself with that pattern, so it is skipped.
REM  The quotes round each path are written \" because CLAUDE_COMMAND is passed to
REM  herdr inside quotes; herdr types them as plain quotes.
REM  <its name>.scratch, where Claude may make and delete test files without asking, is
REM  made here so that it is always one of them. Without it Claude still starts.
:build_claude_command
if not exist "%REPO_DIR%.scratch\" mkdir "%REPO_DIR%.scratch"
if not exist "%REPO_DIR%.scratch\" echo WARNING: could not make %REPO_DIR%.scratch, so Claude has no folder for test files.
set "CLAUDE_COMMAND=claude --model %CLAUDE_MODEL% --dangerously-skip-permissions --verbose"
for /d %%D in ("%REPO_DIR%.*") do if /I not "%%~fD"=="%REPO_DIR%" set "CLAUDE_COMMAND=!CLAUDE_COMMAND! --add-dir \"%%~fD\""
goto :eof


REM -----------------------------------------------------------------------------
REM  :ensure_integration <name>  --  guarantee `herdr integration install <name>`
REM  has run. Skips the install ONLY when `integration status` explicitly reports
REM  that hook as present; every other outcome (not installed, unknown, unreadable
REM  status) falls through to the install, which herdr treats as idempotent.
REM
REM  herdr words a present hook as "<name>: current (vN)" and only says "installed"
REM  in older builds, so we accept BOTH spellings -- findstr treats several /C:
REM  patterns as an OR. Each regex is "<name>:" + optional spaces + the word, so the
REM  "<name>: not installed" line does NOT satisfy it (the "not" breaks the match).
REM -----------------------------------------------------------------------------
:ensure_integration
"%HERDR%" integration status 2>nul | findstr /I /R /C:"%~1: *current" /C:"%~1: *installed" >nul
if not errorlevel 1 (
    echo       herdr %~1 integration already installed
    goto :eof
)
echo       installing herdr %~1 integration hook ...
"%HERDR%" integration install %~1
goto :eof


REM -----------------------------------------------------------------------------
REM  :find_node  --  set NODE (full path of node.exe) and NPM, or leave both blank
REM -----------------------------------------------------------------------------
REM  Looks on PATH, then in the MSI's folder, then in our own download's folder: a
REM  fresh install does not refresh THIS session's PATH. The folder found is put on
REM  PATH, because npm and claude start "node" by name. Node.js without npm does
REM  not count as found.
:find_node
set "NODE="
set "NPM="
for /f "delims=" %%N in ('where node.exe 2^>nul') do if not defined NODE set "NODE=%%N"
if not defined NODE if exist "%ProgramFiles%\nodejs\node.exe" set "NODE=%ProgramFiles%\nodejs\node.exe"
if not defined NODE if exist "%NODE_PORTABLE_DIR%\node.exe" set "NODE=%NODE_PORTABLE_DIR%\node.exe"
if not defined NODE goto :eof
for %%N in ("%NODE%") do set "NODE_DIR=%%~dpN"
if exist "%NODE_DIR%npm.cmd" set "NPM=%NODE_DIR%npm.cmd"
if not defined NPM for /f "delims=" %%N in ('where npm.cmd npm.exe 2^>nul') do if not defined NPM set "NPM=%%N"
if not defined NPM (
    set "NODE="
    goto :eof
)
where node.exe >nul 2>nul || set "PATH=%PATH%;%NODE_DIR%"
goto :eof


REM -----------------------------------------------------------------------------
REM  :portable_node  --  download the newest Node.js LTS into NODE_PORTABLE_DIR
REM -----------------------------------------------------------------------------
REM  Does nothing when that version is already there. The zip must match nodejs.org's
REM  published SHA-256, and it replaces the old folder only once it is unpacked, so a
REM  failed download leaves a working Node.js alone. The npmrc is the one the MSI
REM  ships: it keeps global packages in %APPDATA%\npm, out of the replaced folder.
REM  .NET hashes and unpacks, not Get-FileHash and Expand-Archive: those are missing
REM  when this script is started from PowerShell 7.
:portable_node
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'; [Net.ServicePointManager]::SecurityProtocol = 'Tls12'; $dir = $env:NODE_PORTABLE_DIR; $tmp = $dir + '.' + [guid]::NewGuid().ToString('N').Substring(0, 8); try { $v = @((Invoke-RestMethod 'https://nodejs.org/dist/index.json') | Where-Object { $_.lts })[0].version; $exe = Join-Path $dir 'node.exe'; if ((Test-Path $exe) -and ((& $exe --version) -eq $v)) { exit 0 }; $arch = if ('ARM64' -in $env:PROCESSOR_ARCHITECTURE, $env:PROCESSOR_ARCHITEW6432) { 'arm64' } else { 'x64' }; $name = 'node-' + $v + '-win-' + $arch; $base = 'https://nodejs.org/dist/' + $v + '/'; New-Item -ItemType Directory -Force $tmp | Out-Null; $zip = Join-Path $tmp 'node.zip'; Invoke-WebRequest -UseBasicParsing ($base + $name + '.zip') -OutFile $zip; $sums = (Invoke-WebRequest -UseBasicParsing ($base + 'SHASUMS256.txt')).ToString() -split '\n'; $want = (@($sums | Where-Object { $_.Trim().EndsWith('  ' + $name + '.zip') })[0] -split ' ')[0]; $got = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([IO.File]::ReadAllBytes($zip))) -replace '-'; if ($got -ne $want) { throw 'the download does not match its published SHA-256' }; Add-Type -AssemblyName System.IO.Compression.FileSystem; [IO.Compression.ZipFile]::ExtractToDirectory($zip, $tmp); $new = Join-Path $tmp $name; Set-Content (Join-Path $new 'node_modules\npm\npmrc') 'prefix=${APPDATA}\npm'; if (Test-Path $dir) { Move-Item $dir (Join-Path $tmp 'old') }; try { Move-Item $new $dir } catch { if (Test-Path (Join-Path $tmp 'old')) { Move-Item (Join-Path $tmp 'old') $dir }; throw } } catch { Write-Host ('      WARNING: Node.js download failed: ' + $_.Exception.Message); exit 1 } finally { if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue } }"
goto :eof


REM -----------------------------------------------------------------------------
REM  :find_git  --  set GIT (full path of git.exe), or leave it blank
REM -----------------------------------------------------------------------------
REM  Looks on PATH, then where the installer puts git (for everyone, for one user),
REM  then in our own download's folder. The folder found is put on PATH for Claude
REM  Code, which is also told where git's bash.exe is. That folder's variable must not
REM  be called GIT_DIR: git reads that name as the repository to use, and the pane
REM  inherits it, so every git command there would fail.
:find_git
set "GIT="
for /f "delims=" %%G in ('where git.exe 2^>nul') do if not defined GIT set "GIT=%%G"
for %%D in ("%ProgramFiles%\Git" "%LOCALAPPDATA%\Programs\Git" "%GIT_PORTABLE_DIR%") do if not defined GIT if exist "%%~D\cmd\git.exe" set "GIT=%%~D\cmd\git.exe"
if not defined GIT goto :eof
for %%G in ("%GIT%") do set "GIT_EXE_FOLDER=%%~dpG"
where git.exe >nul 2>nul || set "PATH=%PATH%;%GIT_EXE_FOLDER%"
if not defined CLAUDE_CODE_GIT_BASH_PATH for %%B in ("%GIT_EXE_FOLDER%..\bin\bash.exe") do if exist "%%~fB" set "CLAUDE_CODE_GIT_BASH_PATH=%%~fB"
goto :eof


REM -----------------------------------------------------------------------------
REM  :find_gh  --  set GH to GitHub's command line, and put it on this session's PATH
REM -----------------------------------------------------------------------------
:find_gh
set "GH="
for /f "delims=" %%G in ('where gh.exe 2^>nul') do if not defined GH set "GH=%%G"
if defined GH goto :eof
for %%D in ("%ProgramFiles%\GitHub CLI" "%LOCALAPPDATA%\Programs\GitHub CLI") do if not defined GH if exist "%%~D\gh.exe" set "GH=%%~D\gh.exe"
if not defined GH goto :eof
for %%G in ("%GH%") do set "PATH=%PATH%;%%~dpG"
goto :eof


REM -----------------------------------------------------------------------------
REM  :portable_git  --  download the newest Git for Windows into GIT_PORTABLE_DIR
REM -----------------------------------------------------------------------------
REM  The download must match the SHA-256 GitHub publishes for it. PortableGit, not
REM  the smaller MinGit, because only PortableGit has the bash.exe Claude Code uses.
:portable_git
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'; [Net.ServicePointManager]::SecurityProtocol = 'Tls12'; $dir = $env:GIT_PORTABLE_DIR; $tmp = $dir + '.' + [guid]::NewGuid().ToString('N').Substring(0, 8); try { $arch = if ('ARM64' -in $env:PROCESSOR_ARCHITECTURE, $env:PROCESSOR_ARCHITEW6432) { 'arm64' } else { '64-bit' }; $asset = @((Invoke-RestMethod 'https://api.github.com/repos/git-for-windows/git/releases/latest').assets | Where-Object { $_.name -like ('PortableGit-*-' + $arch + '.7z.exe') })[0]; New-Item -ItemType Directory -Force $tmp | Out-Null; $exe = Join-Path $tmp 'git.exe'; Invoke-WebRequest -UseBasicParsing $asset.browser_download_url -OutFile $exe; $got = 'sha256:' + ([BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([IO.File]::ReadAllBytes($exe))) -replace '-'); if ($got -ne $asset.digest) { throw 'the download does not match its published SHA-256' }; $new = Join-Path $tmp 'new'; $run = Start-Process $exe -ArgumentList '-y', ('-o\"' + $new + '\"') -Wait -PassThru; if ($run.ExitCode -ne 0 -or -not (Test-Path (Join-Path $new 'cmd\git.exe'))) { throw 'the download could not be unpacked' }; if (Test-Path $dir) { Move-Item $dir (Join-Path $tmp 'old') }; Move-Item $new $dir } catch { Write-Host ('      WARNING: git download failed: ' + $_.Exception.Message); exit 1 } finally { if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue } }"
goto :eof


REM -----------------------------------------------------------------------------
REM  :install_claude   --  install Claude Code and all its libraries with npm
REM  :claude_version   --  set CLAUDE_VERSION, or leave it blank if it does not run
REM -----------------------------------------------------------------------------
REM  Claude Code's program itself is an optional dependency, so optional ones are
REM  asked for by name in case this machine's npm settings leave them out.
REM  npm 12 blocks install scripts unless allowed, and Claude Code's puts that
REM  program in place.
:install_claude
call "%NPM%" install -g @anthropic-ai/claude-code@latest --include=optional --allow-scripts=@anthropic-ai/claude-code --no-audit --no-fund
goto :eof

:claude_version
set "CLAUDE_VERSION="
for /f "delims=" %%V in ('call claude --version 2^>nul') do set "CLAUDE_VERSION=%%V"
goto :eof
