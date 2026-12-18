namespace Snip.Eza.Render.Names.Links;

/// <summary>Which platform's path rules split a link's target into its directory and its name.</summary>
public enum LinkPathFlavour
{
    /// <summary>Linux and macOS: <c>/</c> is the only separator and the root.</summary>
    Unix,

    /// <summary>Windows: <c>\</c> and <c>/</c> both separate, a drive prefix such as <c>C:</c> may lead, and <c>\\?\</c> before a drive is dropped.</summary>
    Windows,
}
