using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.Types.Locales;

/// <summary>
/// Babel 2.19.0's <c>UnknownLocaleError</c> (<c>babel/core.py</c>, lines 130-143): no locale data exists for the
/// identifier. Its message is <c>unknown locale 'xx_XX'</c>, the identifier in Python's <c>repr</c>.
/// </summary>
public sealed class BabelUnknownLocaleException : PythonException
{
    /// <summary>Creates the exception as <c>UnknownLocaleError.__init__(identifier)</c> does.</summary>
    /// <param name="identifier">The identifier no locale data exists for.</param>
    public BabelUnknownLocaleException(string identifier)
        : base("babel.core.UnknownLocaleError", $"unknown locale {PythonText.Repr(identifier)}")
    {
        Identifier = identifier;
    }

    /// <summary>Gets the identifier no locale data exists for (<c>self.identifier</c>).</summary>
    public string Identifier { get; }
}
