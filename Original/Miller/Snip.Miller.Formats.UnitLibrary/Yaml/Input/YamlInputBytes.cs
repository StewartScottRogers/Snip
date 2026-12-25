using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>Gives a reader's input as bytes, which the YAML library decodes itself, with its own messages for bytes that are not text.</summary>
internal static class YamlInputBytes
{
    /// <summary>Gives the bytes behind the input.</summary>
    /// <param name="input">The input, of which nothing has been read.</param>
    /// <returns>The stream a UTF-8 <see cref="StreamReader"/> reads, or the text of any other reader as UTF-8. The caller closes <paramref name="input"/>.</returns>
    public static Stream Of(TextReader input) => input is StreamReader { CurrentEncoding: UTF8Encoding or MillerTextEncoding } reader
        ? reader.BaseStream
        : new MemoryStream(MillerTextEncoding.Instance.GetBytes(input.ReadToEnd()));
}
