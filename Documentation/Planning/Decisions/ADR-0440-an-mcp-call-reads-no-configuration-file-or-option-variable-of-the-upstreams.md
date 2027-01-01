# ADR-0440 — An MCP call reads no configuration file or option variable of the upstreams

- **Status:** Accepted; amends ADR-0002, ADR-0007 and ADR-0213 for the MCP server
- **Date:** 2026-12-25
- **Decided by:** Claude under Stewart's delegation (BL-823)

## Context

The upstreams take options from more than their command line. Each source below was found in the code and most were measured through the
MCP server's tool catalogue: with a hostile value, calls failed, were refused or changed their output, and nothing in the answer named
the source. An agent does not know that it has to pass `--no-config`. A `.mlrrc` even counts in the folder the server is started
in, which is often the project worked on, so a file that came with somebody else's repository steered `snip_data`.

For reading them: ADR-0002 promises the upstream's behaviour, and a user may want their settings to hold. That promise is made to a
person or script at a command line, who chose those settings. An MCP caller neither chose nor sees them.

## Decision

**A call through the MCP server takes options from its arguments alone.** The console and the .NET API read every source, as before.

| Command | Ignored: sources of options | Kept |
|---|---|---|
| `snip view` | `/etc/bat/config` (`C:\ProgramData\bat\config`), the user's `config`, `BAT_*`, `PAGER`, and the cache of custom syntaxes and themes | |
| `snip search` | `RIPGREP_CONFIG_PATH` and its file, `RIPGREP_THREADS` | git's excludes, `.ignore`, `.rgignore` |
| `snip fuzzy` | `FZF_DEFAULT_OPTS`, `FZF_DEFAULT_OPTS_FILE` and its file, `FZF_DEFAULT_COMMAND` (a call always has a text as input, so this one was never reached) | |
| `snip disk` | `/etc/gdu.yaml`, `~/.config/gdu/gdu.yaml`, `~/.gdu.yaml`, `BLOCK_SIZE`, `BLOCKSIZE`, `GDU_*`, `COBRA_COMPLETION_DESCRIPTIONS` | the file of `--config-file` |
| `snip data` | `MLRRC`, `~/.mlrrc`, `miller/mlrrc`, `./.mlrrc`, `MLR_*` | the file of `-s` |
| `snip json` | `~/.jq` as a file, which defines functions for every program and can replace `map`; `JQ_COLORS`; `LC_ALL`, `LC_TIME`, `LANG` (the date of `%x` on macOS, ADR-0211) | modules the program imports, also from the folder `~/.jq` |
| `snip find` | fd's own `fd/ignore` | git's excludes, `.ignore`, `.fdignore` |
| `snip list` | `EZA_*`, `EXA_*` (Snip reads no theme file) | git's excludes |
| `snip csv` | `PYTHONIOENCODING`, which sets the default of `-e` | |
| `snip duplicates` | reads none | |
| several | `COLUMNS`, `LINES`, `LS_COLORS`, `NO_COLOR`, `CLICOLOR`, `CLICOLOR_FORCE` | `TZ` |

- **fd's `fd/ignore` is a setting, git's excludes are data.** The first belongs to fd alone and works as an option given to every
  run: files go missing from the answer, also outside a repository. The second is what git itself says about the files of a
  repository, as `.gitignore` is; `--no-ignore-vcs` switches it off in both `snip_find` and `snip_search`. An agent compares a listing with `git status`.
- **Colour variables are ignored too**, though they matter only with `--color=always`: one rule without exceptions is easier to rely
  on, and `COLUMNS=x` alone made every `snip_list` call fail.
- **The time zone stays.** It says where the computer is, as its clock does, and `--tz` and `TZ` in a Miller program override it. An
  unknown `TZ` still fails a `snip_data` call, with mlr's message, which names it.
- **`HOME`, `XDG_CONFIG_HOME`, `PATH` and the like stay.** They say where things are. `$ENV` in jq and `ENV` in Miller show every variable, the
  ignored ones included: there the program asked for the environment.
- **One gate, `UserSettingsGate` in the shared `Snip.UserSettings`**, ambient as `SideEffectGate` is and for the same reasons. It holds the
  one list of variables, and ports read their variables through it. A port that looks for a configuration file itself asks it
  first. Two others were rejected. Adding `--no-config` to a call covers only two upstreams, and bat's leaves its variables in force.
  Clearing the worker process's environment leaves the files, hides variables from `$ENV`, and works in one host only.
- **`SnipToolCatalogue` closes the gate**, not `CommandCatalogue.AllWithoutSideEffects`: what a command may do and where its options come
  from are two questions.
- **No way to pass an option is lost.** The arguments take every option of the upstream. What has no option is out of a call's reach: the colours of
  `JQ_COLORS`, `LS_COLORS` and `EZA_COLORS`, eza's `EZA_STRICT` and `EZA_GRID_ROWS`, a `.mlrrc` profile, and bat's custom syntaxes and themes.
  gdu's styles are read from the file of `--config-file`. mlr's `--profile` says that `.mlrrc` files are not read here.

## Consequences

- A call means the same on every computer with the same files, time zone and git configuration.
- A user who wants a setting to hold for an agent has to tell the agent.
- ADR-0213 still refuses what an option asks for, wherever it came from. Its remark that a pager or `--pre` in the user's settings is
  refused no longer arises through the server, because those are not read.
- `snip view --diagnostic` through the server shows ignored variables as not set, and still shows the configuration files.
- A new variable or configuration file in a port must go through the gate; the tests of `SnipToolCatalogueUserSettingsTests` cover those above.
