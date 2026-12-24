namespace Snip.Ripgrep.Options.Flags;

/// <summary>What became of the config file, which <c>--debug</c> tells. ripgrep decides by the command line alone whether to tell it.</summary>
/// <param name="LogLevel">The level the command line asks for.</param>
/// <param name="IsTurnedOff">Whether the command line has <c>--no-config</c>.</param>
/// <param name="Arguments">The arguments the file held; <see langword="null"/> when no file was read.</param>
public sealed record RipgrepConfigStage(RipgrepLogLevel LogLevel, bool IsTurnedOff, IReadOnlyList<string>? Arguments);
