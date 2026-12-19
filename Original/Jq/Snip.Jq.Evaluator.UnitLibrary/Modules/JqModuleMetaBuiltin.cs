using System.Text;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Core;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Modules;

/// <summary>
/// jq's <c>modulemeta</c> (<c>load_module_meta</c>): the module named by the input, found on the library search path
/// alone, as its metadata object with <c>deps</c> (its directives) and <c>defs</c> (its definitions' <c>name/arity</c>,
/// each once) set; <c>null</c> when it cannot be read, or cannot be parsed (its errors written to stderr).
/// </summary>
/// <param name="settings">The search path, origins and files.</param>
/// <param name="host">The process whose stderr a module's parse errors go to.</param>
internal sealed class JqModuleMetaBuiltin(JqModuleSettings settings, IJqProcessHost host) : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "modulemeta";

    /// <inheritdoc/>
    public int Arity => 0;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        if (input is not Json.Values.JqString name)
        {
            throw new JqError("modulemeta input module name must be a string");
        }

        JqModuleLookup found = JqModuleLocator.Find(name.Value, [.. settings.SearchPaths.Select(path => new Json.Values.JqString(path))], ".jq", settings, null);
        if (found.Path is null)
        {
            throw new JqError(found.Error!);
        }

        byte[]? bytes = settings.Files.Read(found.Path).Bytes;
        return bytes is null ? JqValue.Null : Describe(found.Path, Encoding.UTF8.GetString(bytes));
    }

    private JqValue Describe(string path, string text)
    {
        byte[] source = Encoding.UTF8.GetBytes(text);
        JqParseResult parsed = JqParser.Parse(text);
        JqProgram? program = Library(parsed, path, source);
        if (program is null)
        {
            return JqValue.Null;
        }

        Json.Values.JqArray deps = new(program.Imports.Select(import => JqModuleRequest.From(import).Describe()));
        Json.Values.JqArray defs = new(program.Definitions.Select(definition => $"{definition.Name}/{definition.Parameters.Count}").Distinct().Select(signature => new Json.Values.JqString(signature)));
        return new Json.Values.JqObject([.. JqModuleRequest.Members(JqModuleRequest.ConstantObject(program.Metadata)), new("deps", deps), new("defs", defs)]);
    }

    // jq_parse_library: the parsed library, or null once its parse errors or its main expression are written to stderr.
    private JqProgram? Library(JqParseResult parsed, string path, byte[] source)
    {
        foreach (JqSyntaxError error in parsed.Errors)
        {
            host.WriteStderr(new Json.Values.JqString(JqModuleText.Located(source, error, path, settings.Newline)));
        }

        if (parsed.Errors.Count > 0)
        {
            return null;
        }

        if (parsed.Program!.Body is not null)
        {
            host.WriteStderr(new Json.Values.JqString(JqModuleText.LibraryHasMain(settings.Newline)));
            return null;
        }

        return parsed.Program;
    }
}
