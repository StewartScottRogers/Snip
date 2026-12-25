# Snip.UserSettings.UnitLibrary

The gate every port passes before it takes options from a configuration file or an environment variable, so that a host whose
caller is not the user, the MCP server, runs a command by its arguments alone (ADR-0440).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- References only the BCL. Nothing is ignored unless `UserSettingsGate.StartIgnoring` is in force, so the console and the .NET API
  read every setting.
- A port reads its options' variables through `ReadVariable`, or `WithoutIgnoredSettings` over a reader of its own, never
  through `Environment.GetEnvironmentVariable`. A new variable that sets an option goes in the list here.
- A port asks `IsIgnoring` before it looks for a configuration file itself. A file the arguments name is always read.
- Not settings: ignore files of the searched folders and of git, the time zone, and variables that only say where something is
  (`HOME`, `PATH`). A program that prints the environment, such as jq's `$ENV`, shows all of it.
- The gate follows the execution context into threads and tasks, as `SideEffectGate` does. Never start work without it.
