namespace Snip.Miller;

/// <summary>
/// The rest of a command's output is left unread, because <c>head</c> has ignored it for long enough (<see cref="HeadLimitedCommandOutput"/>). It is no error: the
/// input ends with the last whole record. It is no <see cref="IOException"/> either, which some readers take for the end of the text, and would then give
/// part of a record.
/// </summary>
/// <param name="innerException">What gave up the read.</param>
internal sealed class CommandOutputLeftException(Exception innerException) : Exception("The rest of the command's output is not read.", innerException);
