namespace Snip.Duff;

/// <summary>duff 0.5.2's <c>error()</c>: a message after which duff exits 1.</summary>
/// <param name="message">The message, without the <c>duff: </c> prefix.</param>
internal sealed class DuffFatalException(string message) : Exception(message);
