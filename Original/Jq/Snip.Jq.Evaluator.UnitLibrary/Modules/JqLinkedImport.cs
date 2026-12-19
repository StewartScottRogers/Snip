using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Modules;

/// <summary>One directive the linker resolved: a loaded jq module under an alias (none for <c>include</c>), or a data file's value.</summary>
internal sealed class JqLinkedImport
{
    private JqLinkedImport(string? alias, JqLoadedModule? module, string? seed)
    {
        Alias = alias;
        Module = module;
        Seed = seed;
    }

    /// <summary>Gets the alias, or <see langword="null"/> for <c>include</c>.</summary>
    public string? Alias { get; }

    /// <summary>Gets the loaded module, or <see langword="null"/> for data.</summary>
    public JqLoadedModule? Module { get; }

    /// <summary>Gets the hidden variable the data value is bound to, or <see langword="null"/> for a module.</summary>
    public string? Seed { get; }

    /// <summary>Makes a module import or include.</summary>
    public static JqLinkedImport Code(string? alias, JqLoadedModule module) => new(alias, module, null);

    /// <summary>Makes a data import, whose value is bound to <paramref name="seed"/>.</summary>
    public static JqLinkedImport Data(string alias, string seed) => new(alias, null, seed);
}
