using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Finder.Loop;

/// <summary>The keys the tests press.</summary>
internal static class Keys
{
    public static FzfKeyEvent Enter { get; } = Named(FzfKey.Enter);

    public static FzfKeyEvent Escape { get; } = Named(FzfKey.Escape);

    public static FzfKeyEvent Up { get; } = Named(FzfKey.Up);

    public static FzfKeyEvent Down { get; } = Named(FzfKey.Down);

    public static FzfKeyEvent Left { get; } = Named(FzfKey.Left);

    public static FzfKeyEvent Tab { get; } = Named(FzfKey.Tab);

    public static FzfKeyEvent F5 { get; } = Named(FzfKey.F5);

    public static FzfKeyEvent Backspace { get; } = Named(FzfKey.Backspace);

    public static FzfKeyEvent Of(Rune character) => new(FzfKey.Character, FzfKeyModifiers.None, character, []);

    public static FzfKeyEvent Of(char character) => Of(new Rune(character));

    public static FzfKeyEvent Ctrl(char character) => new(FzfKey.Character, FzfKeyModifiers.Ctrl, new Rune(character), []);

    private static FzfKeyEvent Named(FzfKey key) => new(key, FzfKeyModifiers.None, null, []);
}
