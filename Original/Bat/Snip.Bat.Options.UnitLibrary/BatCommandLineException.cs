namespace Snip.Bat.Options;

/// <summary>A clap command-line error of bat: exit code 2 with <see cref="Exception.Message"/> on standard error.</summary>
/// <param name="message">The exact bytes bat writes to standard error.</param>
internal sealed class BatCommandLineException(string message) : Exception(message);
