using System.Buffers;

namespace Snip.Mcp.Protocol.JsonRpc;

/// <summary>Splits a stream into the newline-terminated lines that each hold one message.</summary>
/// <param name="input">The stream to read. The reader does not close it.</param>
internal sealed class MessageLineReader(Stream input)
{
    /// <summary>The longest line accepted, in bytes without its newline. It bounds the memory one message takes.</summary>
    public const int MaximumLineLength = 4 * 1024 * 1024;

    private readonly byte[] _buffer = new byte[64 * 1024];

    private readonly ArrayBufferWriter<byte> _line = new();

    private int _unreadStart;

    private int _unreadEnd;

    private bool _isLineTooLong;

    /// <summary>Reads the next line that is not blank. A last line with no newline counts as a line.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The line without its newline, or null at the end of the input.</returns>
    /// <exception cref="JsonRpcException">The line is longer than <see cref="MaximumLineLength"/>. The next call reads the line after it.</exception>
    public async ValueTask<byte[]?> ReadLineAsync(CancellationToken cancellationToken)
    {
        while (await FillLineAsync(cancellationToken))
        {
            byte[] line = TakeLine();
            if (line.AsSpan().IndexOfAnyExcept(" \t\r"u8) >= 0)
            {
                return line;
            }
        }

        return null;
    }

    private async ValueTask<bool> FillLineAsync(CancellationToken cancellationToken)
    {
        while (!TryCompleteLineFromBuffer())
        {
            _unreadStart = 0;
            _unreadEnd = await input.ReadAsync(_buffer, cancellationToken);
            if (_unreadEnd == 0)
            {
                return _isLineTooLong || _line.WrittenCount > 0;
            }
        }

        return true;
    }

    private bool TryCompleteLineFromBuffer()
    {
        ReadOnlySpan<byte> unread = _buffer.AsSpan(_unreadStart, _unreadEnd - _unreadStart);
        int newline = unread.IndexOf((byte)'\n');
        if (newline < 0)
        {
            AppendToLine(unread);
            _unreadStart = _unreadEnd;
            return false;
        }

        AppendToLine(unread[..newline]);
        _unreadStart += newline + 1;
        return true;
    }

    private void AppendToLine(ReadOnlySpan<byte> bytes)
    {
        _isLineTooLong |= _line.WrittenCount + bytes.Length > MaximumLineLength;
        if (!_isLineTooLong)
        {
            _line.Write(bytes);
        }
    }

    private byte[] TakeLine()
    {
        byte[] line = _line.WrittenSpan.ToArray();
        bool isLineTooLong = _isLineTooLong;
        _line.ResetWrittenCount();
        _isLineTooLong = false;
        return isLineTooLong
            ? throw new JsonRpcException(JsonRpcErrorCodes.InvalidRequest, $"Invalid Request: the message is longer than {MaximumLineLength} bytes.", null)
            : line;
    }
}
