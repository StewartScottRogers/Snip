namespace Snip.Bat.Themes.Selection;

/// <summary>A terminal with a known colour scheme.</summary>
internal sealed class FakeColourSchemeDetector(bool shouldDetect, ColourScheme? colourScheme) : IColourSchemeDetector
{
    public bool ShouldDetect => shouldDetect;

    public int Asked { get; private set; }

    public ColourScheme? Detect()
    {
        Asked++;
        return colourScheme;
    }
}
