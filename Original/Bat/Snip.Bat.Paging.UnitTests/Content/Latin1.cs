using System.Text;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Writes test bytes as text: each character U+0000 to U+00FF stands for the byte of that value.</summary>
internal static class Latin1
{
    public static byte[] Bytes(string text)
    {
        return Encoding.Latin1.GetBytes(text);
    }
}
