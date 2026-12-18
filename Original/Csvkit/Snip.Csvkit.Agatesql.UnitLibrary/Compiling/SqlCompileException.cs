using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agatesql.Compiling;

/// <summary>SQLAlchemy's <c>sqlalchemy.exc.CompileError</c>, which csvkit reports as <c>CompileError: message</c>.</summary>
/// <param name="message">SQLAlchemy's message.</param>
public sealed class SqlCompileException(string message) : PythonException("CompileError", message);
