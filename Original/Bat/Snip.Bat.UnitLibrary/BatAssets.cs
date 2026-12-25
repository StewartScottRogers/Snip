using Snip.Bat.Cache;
using Snip.Bat.Syntax.Definitions;
using Snip.Bat.Syntax.Highlighting;
using Snip.Bat.Syntax.Selection.Catalogue;
using Snip.Bat.Syntax.Selection.Mapping;
using Snip.Bat.Themes.Engine;
using Snip.Bat.Themes.Selection;
using Snip.SideEffects;
using Snip.UserSettings;

namespace Snip.Bat;

/// <summary>bat's <c>HighlightingAssets</c>: the syntaxes and themes of one run, each loaded only when it is first needed. The built-in
/// ones are loaded and linked once per process; the user's own come from the cache <c>cache --build</c> writes.</summary>
internal sealed class BatAssets
{
    // Syntaxes bat's builtin rules name that Snip leaves out for want of a licence (ADR-0044).
    private static readonly string[] UnbundledSyntaxes = ["F#", "INI", "SSH Config"];

    private readonly Lazy<SyntaxCatalogue> catalogue;
    private readonly Lazy<LinkedSyntaxSet> linked;
    private readonly ThemeCatalogue themes;
    private readonly string[] customSyntaxNames;

    private BatAssets(Func<SyntaxCatalogue> loadCatalogue, ThemeCatalogue themes, string[] customSyntaxNames)
    {
        catalogue = new(loadCatalogue);
        linked = new(() => new LinkedSyntaxSet(Catalogue.Syntaxes));
        this.themes = themes;
        this.customSyntaxNames = customSyntaxNames;
    }

    /// <summary>Gets the built-in syntaxes and themes alone.</summary>
    public static BatAssets BuiltIn { get; } = new(SyntaxCatalogue.LoadEmbedded, ThemeCatalogue.Embedded, []);

    /// <summary>Gets the syntaxes, for choosing one.</summary>
    /// <exception cref="BatErrorException">A syntax in the cache cannot be read.</exception>
    public SyntaxCatalogue Catalogue => catalogue.Value;

    /// <summary>Gets the same syntaxes linked to each other, for highlighting.</summary>
    public LinkedSyntaxSet Linked => linked.Value;

    /// <summary>Gets the themes' names in the order bat lists them.</summary>
    public IReadOnlyList<string> ThemeNames => themes.Names;

    /// <summary>Loads a run's assets, as bat's <c>assets_from_cache_or_binary</c>: first, with syntaxes or themes in the config directory
    /// and no cache yet, it builds the cache. Where no file may be written (ADR-0213) it does not, and the built-in ones are used, as they are where the user's settings are ignored (ADR-0440).</summary>
    /// <param name="system">The environment.</param>
    /// <param name="usesCustomAssets">Whether the user's own are used: not with <c>--no-custom-assets</c>.</param>
    /// <param name="error">Standard error, for the build's progress and warnings.</param>
    /// <returns>The assets.</returns>
    /// <exception cref="BatErrorException">Another version of Snip wrote the cache.</exception>
    public static BatAssets Load(BatSystem system, bool usesCustomAssets, TextWriter error) =>
        usesCustomAssets && !UserSettingsGate.IsIgnoring ? LoadWithCustom(system, error) : BuiltIn;

    /// <summary>bat's builtin mapping rules, where one that names a syntax Snip does not bundle, and the user has not added, maps to no
    /// syntax: a file it matches is then printed as Plain Text rather than refused for an unknown syntax.</summary>
    /// <param name="platform">The operating system whose rules bat has.</param>
    /// <param name="readVariable">Reads an environment variable, or <see langword="null"/> when it is not set.</param>
    /// <returns>The rules.</returns>
    public IReadOnlyList<SyntaxMappingRule> BuiltinRules(MappingPlatform platform, Func<string, string?> readVariable) =>
        [.. BatBuiltinMappings.For(platform, readVariable).Select(rule => UnbundledSyntaxes.Contains(rule.SyntaxName) && !customSyntaxNames.Contains(rule.SyntaxName!, StringComparer.OrdinalIgnoreCase)
            ? new SyntaxMappingRule(rule.Glob, SyntaxMappingTargetKind.MapToUnknown, null, caseSensitive: false)
            : rule)];

    /// <summary>Finds a theme as bat does, with its warnings.</summary>
    /// <param name="name">The chosen theme's name.</param>
    /// <param name="error">Standard error, for the warnings.</param>
    /// <returns>The theme.</returns>
    /// <exception cref="BatErrorException">There is no such theme and no default one, where bat panics, or a theme in the cache cannot be read.</exception>
    public Theme ResolveTheme(string name, TextWriter error)
    {
        try
        {
            return themes.Resolve(name, error);
        }
        catch (ThemeReadException unreadable)
        {
            throw new BatErrorException(unreadable.Message);
        }
    }

    private static BatAssets LoadWithCustom(BatSystem system, TextWriter error)
    {
        CustomAssetsFile cache = new(system.UserFiles, system.CacheDirectory);
        if (!cache.IsPresent)
        {
            if (SideEffectGate.IsRefusing || !CustomAssetsBuilder.HasSources(system.UserFiles, system.ConfigDirectory))
            {
                return BuiltIn;
            }

            BuildCache(system, error);
        }

        return cache.Read(error) is CustomAssets custom ? With(custom) : BuiltIn;
    }

    private static BatAssets With(CustomAssets custom) => new(
        () => LoadCatalogue(custom),
        new ThemeCatalogue(LastOfEachName(custom.Themes), includesEmbedded: !custom.Blank),
        [.. custom.Syntaxes.Select(syntax => syntax.Name)]);

    private static Dictionary<string, string> LastOfEachName(IReadOnlyList<CustomAsset> assets) =>
        assets.GroupBy(theme => theme.Name, StringComparer.Ordinal).ToDictionary(themes => themes.Key, themes => themes.Last().Text, StringComparer.Ordinal);

    // The texts were read without an error when the cache was built, so an error here means that something else wrote the cache.
    private static SyntaxCatalogue LoadCatalogue(CustomAssets custom)
    {
        try
        {
            IReadOnlyList<SyntaxDefinition> others = custom.Blank ? [SyntaxCatalogue.LoadPlainText()] : BuiltIn.Catalogue.Syntaxes;
            return new SyntaxCatalogue([.. others, .. custom.Syntaxes.Select(syntax => CustomSyntaxText.Load(syntax.Text, syntax.Name))]);
        }
        catch (SyntaxDefinitionException)
        {
            throw new BatErrorException("Could not parse cached syntax set");
        }
    }

    private static void BuildCache(BatSystem system, TextWriter error)
    {
        error.Write("bat: custom themes or syntaxes found, building cache ...\n");
        try
        {
            new CustomAssetsBuilder(system.UserFiles, error).Build(system.ConfigDirectory, system.CacheDirectory, blank: false);
        }
        catch (BatErrorException failed)
        {
            error.Write($"bat: automatic cache build failed ({failed.Message}), falling back to integrated assets.\n");
        }
    }
}
