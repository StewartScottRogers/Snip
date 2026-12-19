using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;
using JqImport = Snip.Jq.Parser.Syntax.JqImport;
using JqNode = Snip.Jq.Parser.Syntax.JqNode;

namespace Snip.Jq.Evaluator.Modules;

/// <summary>
/// One <c>import</c> or <c>include</c> as jq's linker sees it (<c>gen_import</c> and <c>gen_import_meta</c>): the
/// path, the alias (none for <c>include</c>), whether it imports JSON data, and its metadata object.
/// </summary>
/// <param name="RelativePath">The path the directive names.</param>
/// <param name="Alias">The name after <c>as</c>, without any <c>$</c>; <see langword="null"/> for <c>include</c>.</param>
/// <param name="IsData">Whether it was written <c>as $name</c>.</param>
/// <param name="Metadata">The constant object after the path, or an empty object.</param>
internal sealed record JqModuleRequest(string RelativePath, string? Alias, bool IsData, JqObject Metadata)
{
    /// <summary>Gets whether the metadata says <c>optional: true</c>: a module not found or not readable is skipped.</summary>
    public bool IsOptional => Flag("optional");

    /// <summary>Gets whether the metadata says <c>raw: true</c>: a data file is read as one string.</summary>
    public bool IsRaw => Flag("raw");

    /// <summary>Gets the request for the directive in a program.</summary>
    /// <param name="import">The parsed directive.</param>
    /// <returns>The request.</returns>
    public static JqModuleRequest From(JqImport import)
    {
        return new JqModuleRequest(import.Path, import.Alias, import.IsData, ConstantObject(import.Metadata));
    }

    /// <summary>Gets the object <c>modulemeta</c> lists for the directive: its metadata, then <c>as</c>, <c>is_data</c> and <c>relpath</c>.</summary>
    /// <returns>The object.</returns>
    public JqObject Describe()
    {
        IEnumerable<KeyValuePair<string, JqValue>> alias = Alias is null ? [] : [new("as", new JqString(Alias))];
        return new JqObject([
            .. Members(Metadata),
            .. alias,
            new("is_data", IsData ? JqValue.True : JqValue.False),
            new("relpath", new JqString(RelativePath)),
        ]);
    }

    /// <summary>Gets the search path the directive is looked for on, as jq's <c>default_search</c> does.</summary>
    /// <param name="librarySearchPaths">The library search path.</param>
    /// <returns>The metadata's <c>search</c> (an array, or one value), or <c>.</c> followed by the library search path.</returns>
    public IReadOnlyList<JqValue> Search(IReadOnlyList<string> librarySearchPaths)
    {
        if (!Metadata.TryGetValue("search", out JqValue? search))
        {
            return [new JqString("."), .. librarySearchPaths.Select(path => new JqString(path))];
        }

        return search is JqArray array ? array.Elements : [search];
    }

    /// <summary>Gets the value of metadata the parser has checked is a constant object, or an empty object for none.</summary>
    /// <param name="metadata">The metadata, or <see langword="null"/>.</param>
    /// <returns>The object.</returns>
    public static JqObject ConstantObject(JqNode? metadata)
    {
        if (metadata is null)
        {
            return new JqObject([]);
        }

        JqInterpreter interpreter = new(new JqBuiltinCatalogue(), new JqRunContext());
        return (JqObject)interpreter.Evaluate(metadata, JqValue.Null, JqScope.Empty).Single();
    }

    /// <summary>Gets an object's members, in its key order.</summary>
    /// <param name="value">The object.</param>
    /// <returns>The members.</returns>
    public static IEnumerable<KeyValuePair<string, JqValue>> Members(JqObject value)
    {
        foreach (string key in value.Keys)
        {
            value.TryGetValue(key, out JqValue? member);
            yield return new KeyValuePair<string, JqValue>(key, member!);
        }
    }

    private bool Flag(string name) => Metadata.TryGetValue(name, out JqValue? value) && value is JqBoolean { Value: true };
}
