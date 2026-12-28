using System.Text;
using Snip.Globset;

namespace Snip.Ripgrep.Options.FileTypes;

/// <summary>
/// rg's file type definitions and its <c>-t</c>/<c>-T</c> selections, changed in the order the flags are given:
/// <c>--type-clear</c>, <c>--type-add</c>, <c>-t</c> and <c>-T</c>. A port of the ignore crate's
/// <c>TypesBuilder</c>.
/// </summary>
public sealed class FileTypeTable
{
    private readonly Dictionary<string, List<string>> _definitions = new(StringComparer.Ordinal);
    private readonly List<(bool IsSelect, string Name)> _selections = [];

    /// <summary>Creates a table holding rg 16.0.0's built-in types and no selections.</summary>
    public FileTypeTable()
    {
        foreach ((string name, string[] globs) in BuiltInFileTypes.Definitions)
        {
            _definitions[name] = [.. globs];
        }
    }

    /// <summary>Removes every glob of a type, as <c>--type-clear</c> does; a type not defined is ignored.</summary>
    /// <param name="name">The type name.</param>
    public void Clear(string name) => _definitions.Remove(name);

    /// <summary>
    /// Adds a <c>--type-add</c> definition: <c>type:glob</c> adds one glob, <c>type:include:a,b</c> adds every glob
    /// the named types have now.
    /// </summary>
    /// <param name="definition">The definition as given.</param>
    /// <exception cref="FileTypeException">The definition has another shape, an empty part, a type name that is not letters and numbers or is <c>all</c>, or includes a type not defined.</exception>
    public void Add(string definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        string[] parts = definition.Split(':');
        if (parts.Length == 2 && parts[1].Length > 0)
        {
            AddGlob(parts[0], parts[1]);
            return;
        }

        if (parts.Length != 3 || parts[1] != "include" || parts[2].Length == 0)
        {
            throw new FileTypeException();
        }

        AddIncluded(parts[0], parts[2].Split(','));
    }

    private void AddIncluded(string name, string[] included)
    {
        if (!Array.TrueForAll(included, _definitions.ContainsKey))
        {
            throw new FileTypeException();
        }

        foreach (string type in included)
        {
            foreach (string glob in _definitions[type].ToArray())
            {
                AddGlob(name, glob);
            }
        }
    }

    /// <summary>Selects a type to search, as <c>-t</c> does; <c>all</c> selects every type defined now.</summary>
    /// <param name="name">The type name.</param>
    public void Select(string name) => AddSelection(isSelect: true, name);

    /// <summary>Selects a type to skip, as <c>-T</c> does; <c>all</c> skips every type defined now.</summary>
    /// <param name="name">The type name.</param>
    public void Negate(string name) => AddSelection(isSelect: false, name);

    /// <summary>Formats <c>--type-list</c>: one <c>name: glob, glob</c> line per type, names and globs in sorted order.</summary>
    /// <returns>The listing, each line ending in a line feed.</returns>
    public string FormatTypeList()
    {
        StringBuilder listing = new();
        foreach (KeyValuePair<string, List<string>> definition in _definitions.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            listing.Append(definition.Key).Append(": ")
                .AppendJoin(", ", definition.Value.Order(StringComparer.Ordinal)).Append('\n');
        }

        return listing.ToString();
    }

    /// <summary>Compiles the selections into a matcher.</summary>
    /// <returns>The matcher.</returns>
    /// <exception cref="FileTypeException">A selected type is not defined, or one of its globs does not parse.</exception>
    public FileTypeMatcher Build()
    {
        GlobOptions options = new()
        {
            LiteralSeparator = true,
            BackslashEscapes = !OperatingSystem.IsWindows(),
            BackslashIsSeparatorBesideDoubleStar = OperatingSystem.IsWindows(),
            Rules = GlobRules.Ripgrep16,
        };
        List<FileTypeSelection> selections = [];
        foreach ((bool isSelect, string name) in _selections)
        {
            if (!_definitions.TryGetValue(name, out List<string>? globs))
            {
                throw new FileTypeException(FileTypeException.UnrecognizedFileTypeMessage(name));
            }

            selections.Add(new FileTypeSelection(isSelect, new FileTypeDefinition(name, [.. globs]), new GlobSet(globs.Select(glob => Compile(glob, options)).ToArray())));
        }

        return new FileTypeMatcher(selections);
    }

    private static Glob Compile(string glob, GlobOptions options)
    {
        try
        {
            return Glob.Parse(glob, options);
        }
        catch (GlobSyntaxException error)
        {
            throw new FileTypeException(FileTypeGlobErrorText.Format(error), error);
        }
    }

    private void AddGlob(string name, string glob)
    {
        if (name == "all" || name.Length == 0 || !name.EnumerateRunes().All(rune => Rune.IsLetter(rune) || Rune.IsNumber(rune)))
        {
            throw new FileTypeException();
        }

        if (!_definitions.TryGetValue(name, out List<string>? globs))
        {
            globs = [];
            _definitions[name] = globs;
        }

        globs.Add(glob);
    }

    private void AddSelection(bool isSelect, string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name == "all")
        {
            _selections.AddRange(_definitions.Keys.Select(type => (isSelect, type)));
            return;
        }

        _selections.Add((isSelect, name));
    }
}
