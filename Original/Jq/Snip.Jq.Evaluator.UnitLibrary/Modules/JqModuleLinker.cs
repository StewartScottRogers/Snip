using System.Text;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser;
using Snip.UserSettings;
using JqFunctionDefinition = Snip.Jq.Parser.Syntax.JqFunctionDefinition;
using JqProgram = Snip.Jq.Parser.Syntax.JqProgram;

namespace Snip.Jq.Evaluator.Modules;

/// <summary>
/// Links a program's modules as jq-1.8.2's src/linker.c does (<c>load_program</c>, <c>process_dependencies</c>,
/// <c>load_library</c>): <c>~/.jq</c> as an optional include, then each directive from the last to the first, each
/// module read, parsed and linked once (a module still loading when it is imported again is a circular import), its
/// definitions resolved against the prelude, its own directives and its earlier definitions.
/// </summary>
/// <param name="settings">The search path, origins, home directory and files.</param>
/// <param name="isBuiltin">Whether a name and arity is an intrinsic or a catalogue builtin.</param>
/// <param name="preludeNames">The names the prelude puts in sight.</param>
internal sealed class JqModuleLinker(JqModuleSettings settings, Func<string, int, bool> isBuiltin, JqNames preludeNames)
{
    private readonly Dictionary<string, JqLoadedModule?> libraries = new(StringComparer.Ordinal);
    private readonly List<JqModuleError> reported = [];
    private readonly Dictionary<string, JqValue> seeds = new(StringComparer.Ordinal);
    private int sequence;

    /// <summary>Links the main program's directives.</summary>
    /// <param name="program">The parsed program.</param>
    /// <returns>The link.</returns>
    public JqModuleLink Link(JqProgram program)
    {
        List<JqModuleRequest> requests = [.. HomeRequest(), .. program.Imports.Select(JqModuleRequest.From)];
        List<JqLinkedImport> linked = [];
        int errors = ProcessDependencies(requests, settings.ProgramOrigin, linked);
        JqLinkedImports imports = new(linked);
        IEnumerable<KeyValuePair<string, JqValue>> variables = imports.Bindings.Select(binding => new KeyValuePair<string, JqValue>(binding.Name, seeds[binding.Seed]));
        return new JqModuleLink(reported, errors, imports, imports.Names(preludeNames), [.. seeds, .. variables]);
    }

    private IEnumerable<JqModuleRequest> HomeRequest()
    {
        // ~/.jq is a setting of the user's. A module the program imports from there is not (ADR-0440).
        if (settings.Home is not null && !UserSettingsGate.IsIgnoring)
        {
            JqObject metadata = new([new("optional", JqValue.True), new("search", new JqString(settings.Home))]);
            yield return new JqModuleRequest(string.Empty, null, false, metadata);
        }
    }

    // process_dependencies: from the last directive to the first; a module not found or a circular import ends it
    // with one error, discarding the count so far, as jq does.
    private int ProcessDependencies(IReadOnlyList<JqModuleRequest> requests, string libraryOrigin, List<JqLinkedImport> linked)
    {
        int errors = 0;
        for (int index = requests.Count - 1; index >= 0; index--)
        {
            int? added = LinkRequest(requests[index], libraryOrigin, linked);
            if (added is null)
            {
                return 1;
            }

            errors += added.Value;
        }

        linked.Reverse();
        return errors;
    }

    private int? LinkRequest(JqModuleRequest request, string libraryOrigin, List<JqLinkedImport> linked)
    {
        string suffix = request.IsData ? ".json" : ".jq";
        JqModuleLookup found = JqModuleLocator.Find(request.RelativePath, request.Search(settings.SearchPaths), suffix, settings, libraryOrigin);
        if (found.Path is null)
        {
            return request.IsOptional ? 0 : Fatal(found.Error!);
        }

        return request.IsData ? LinkData(request, found.Path, linked) : LinkLibrary(request, found.Path, linked);
    }

    private int LinkData(JqModuleRequest request, string path, List<JqLinkedImport> linked)
    {
        JqValue? data = JqModuleData.Load(path, settings.Files.Read(path), request.IsRaw, out string? failure);
        if (data is null)
        {
            return request.IsOptional ? 0 : Report(failure!, newline => JqModuleText.LoadFailure(path, failure!, newline));
        }

        string seed = $"*data-{seeds.Count}";
        seeds[seed] = data;
        linked.Add(JqLinkedImport.Data(request.Alias!, seed));
        return 0;
    }

    private int? LinkLibrary(JqModuleRequest request, string path, List<JqLinkedImport> linked)
    {
        if (libraries.TryGetValue(path, out JqLoadedModule? loaded))
        {
            if (loaded is null)
            {
                return Fatal($"circular import of {path}");
            }

            linked.Add(JqLinkedImport.Code(request.Alias, loaded));
            return 0;
        }

        (int errors, JqLoadedModule? module) = LoadLibrary(path, request.IsOptional);
        if (module is not null)
        {
            linked.Add(JqLinkedImport.Code(request.Alias, module));
        }

        return errors;
    }

    private (int Errors, JqLoadedModule? Module) LoadLibrary(string path, bool optional)
    {
        JqModuleFileContent content = settings.Files.Read(path);
        if (content.Bytes is null)
        {
            string failure = $"Could not open {path}: {content.OpenFailure}";
            return (optional ? 0 : Report(failure, newline => JqModuleText.LoadFailure(path, failure, newline)), null);
        }

        string text = Encoding.UTF8.GetString(content.Bytes);
        byte[] source = Encoding.UTF8.GetBytes(text);
        JqParseResult parsed = JqParser.Parse(text);
        if (parsed.Errors.Count > 0)
        {
            return (parsed.Errors.Sum(error => Report(error.Message, newline => JqModuleText.Located(source, error, path, newline))), null);
        }

        JqProgram program = parsed.Program!;
        if (program.Body is not null)
        {
            return (Report(JqModuleText.LibraryHasMainMessage, JqModuleText.LibraryHasMain), null);
        }

        return Load(path, source, program);
    }

    private (int Errors, JqLoadedModule Module) Load(string path, byte[] source, JqProgram program)
    {
        libraries[path] = null;
        List<JqLinkedImport> linked = [];
        int errors = ProcessDependencies(program.Imports.Select(import => JqModuleRequest.From(import)).ToList(), JqModuleLocator.DirectoryOf(path), linked);
        JqLoadedModule module = Resolve(path, source, program.Definitions, new JqLinkedImports(linked));
        libraries[path] = module;
        return (errors, module);
    }

    // Each definition is resolved on its own, so its errors and the calls it makes are its own; a definition's
    // errors are those plus the errors of every earlier definition or linked function it calls.
    private JqLoadedModule Resolve(string path, byte[] source, IReadOnlyList<JqFunctionDefinition> definitions, JqLinkedImports imports)
    {
        JqNames names = imports.Names(preludeNames);
        Dictionary<string, int> latest = new(StringComparer.Ordinal);
        List<IReadOnlyList<JqModuleError>> reaches = [];
        for (int index = 0; index < definitions.Count; index++)
        {
            JqFunctionDefinition definition = definitions[index];
            string signature = $"{definition.Name}/{definition.Parameters.Count}";
            JqResolver resolver = new(isBuiltin, imports.VariableNames);
            names = resolver.ResolveDefinition(definition, names);
            IEnumerable<JqModuleError> own = resolver.Errors.Select(error => NewError(error.Message, newline => JqModuleText.Located(source, error, path, newline)));
            IEnumerable<JqModuleError> called = resolver.Calls.Where(call => call != signature)
                .SelectMany(call => latest.TryGetValue(call, out int earlier) ? reaches[earlier] : imports.ErrorsOf(call));
            reaches.Add(JqModuleError.Union([.. own, .. called]));
            latest[signature] = index;
        }

        IReadOnlyList<JqModuleExport> exports = [.. latest.OrderBy(entry => entry.Value).Select(entry => Export(definitions[entry.Value], entry.Value, reaches[entry.Value]))];
        return new JqLoadedModule(definitions, imports, exports);
    }

    private static JqModuleExport Export(JqFunctionDefinition definition, int index, IReadOnlyList<JqModuleError> errors)
    {
        return new JqModuleExport(definition.Name, definition.Parameters.Count, index, errors);
    }

    private JqModuleError NewError(string message, Func<string, string> render) => new(message, sequence++, render);

    private int Report(string message, Func<string, string> render)
    {
        reported.Add(NewError(message, render));
        return 1;
    }

    private int? Fatal(string message)
    {
        Report(message, newline => JqModuleText.Plain(message, newline));
        return null;
    }
}
