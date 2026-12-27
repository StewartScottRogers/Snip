@echo off
setlocal
pushd "%~dp0"
REM Always run the newest Sonnet model. "sonnet" is a moving alias that Claude
REM Code resolves to the newest Sonnet release at launch, so this file
REM does not go stale when a newer model ships. Honour CLAUDE_MODEL if the caller set
REM one (e.g. hrdrClaudeNative.cmd forwards it into the herdr pane), which allows
REM pinning an exact id such as claude-sonnet-5-6 or claude-opus-5-6.
if not defined CLAUDE_MODEL set "CLAUDE_MODEL=sonnet"
REM  List the messages from the linked repositories (Messages\README.md). This never stops the launch.
REM  Delayed expansion is off for it, because it would swallow the "!" that makes git run its own shell.
setlocal DisableDelayedExpansion
if exist "Messages\messages.sh" git -c "alias.messages=!sh Messages/messages.sh" messages check
endlocal
call claude --model %CLAUDE_MODEL% --dangerously-skip-permissions --verbose
popd
endlocal
