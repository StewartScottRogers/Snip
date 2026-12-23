using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Input;

/// <summary>
/// Turns bytes read from a terminal in VT mode into <see cref="FzfTerminalEvent"/>s as fzf 0.76.0's light
/// renderer does (<c>src/tui/light.go</c>, MIT; Windows reads the same bytes with virtual terminal input on).
/// Bytes may come in any pieces: what cannot be decoded yet waits for the next read. An Escape alone is
/// the Escape key once <see cref="EscapeDelay"/> passes with nothing after it, and Alt and the key when
/// the key comes sooner; a UTF-8 character's first bytes wait as long for the rest; a CSI or SS3 sequence
/// with no final byte waits at least <see cref="DefaultEscapeDelay"/> and is then read as fzf reads it,
/// which for a lone <c>ESC[</c> or <c>ESC O</c> means waiting for the next key. Time comes from the
/// <see cref="TimeProvider"/>, so nothing here sleeps: a reader calls <see cref="DecodeExpired"/> after
/// <see cref="TimeUntilExpiry"/>.
/// </summary>
public sealed class FzfInputDecoder
{
    /// <summary>fzf's escape delay when <c>ESCDELAY</c> is not set: 100 milliseconds.</summary>
    public static readonly TimeSpan DefaultEscapeDelay = TimeSpan.FromMilliseconds(100);

    private static readonly byte[] PasteEnd = "\e[201~"u8.ToArray();

    private readonly TimeProvider timeProvider;
    private readonly List<byte> buffer = [];
    private long lastArrival;
    private TimeSpan? waitLimit;

    /// <summary>The length the buffer had when an unfinished sequence began waiting for the next read; 0 when none is.</summary>
    private int unfinishedLength;

    /// <summary>Creates a decoder with fzf's default escape delay.</summary>
    /// <param name="timeProvider">The clock that decides when an Escape stands alone.</param>
    public FzfInputDecoder(TimeProvider timeProvider)
        : this(timeProvider, DefaultEscapeDelay)
    {
    }

    /// <summary>Creates a decoder.</summary>
    /// <param name="timeProvider">The clock that decides when an Escape stands alone.</param>
    /// <param name="escapeDelay">How long an Escape waits for a key that would make it Alt (<see cref="EscapeDelayFrom"/>).</param>
    public FzfInputDecoder(TimeProvider timeProvider, TimeSpan escapeDelay)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        this.timeProvider = timeProvider;
        EscapeDelay = escapeDelay < TimeSpan.Zero ? TimeSpan.Zero : escapeDelay;
        lastArrival = timeProvider.GetTimestamp();
    }

    /// <summary>How long an Escape waits for a key that would make it Alt.</summary>
    public TimeSpan EscapeDelay { get; }

    /// <summary>
    /// How long until <see cref="DecodeExpired"/> can decode the bytes waiting, or null when none wait on
    /// the clock (nothing is waiting, or what waits needs more bytes: an unfinished sequence or a paste).
    /// </summary>
    public TimeSpan? TimeUntilExpiry
    {
        get
        {
            if (waitLimit is not TimeSpan limit)
            {
                return null;
            }

            TimeSpan remaining = limit - timeProvider.GetElapsedTime(lastArrival);
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
    }

    /// <summary>The escape delay fzf takes from the <c>ESCDELAY</c> variable: its milliseconds, or 100 when it is unset or not a number.</summary>
    /// <param name="escDelay">The variable's value, or null when unset.</param>
    /// <returns>The delay, never negative.</returns>
    public static TimeSpan EscapeDelayFrom(string? escDelay) =>
        int.TryParse(escDelay, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int milliseconds)
            ? TimeSpan.FromMilliseconds(Math.Max(0, milliseconds))
            : DefaultEscapeDelay;

    /// <summary>Takes bytes read from the terminal and returns the events they complete.</summary>
    /// <param name="bytes">The bytes, as read.</param>
    /// <returns>The events, in order; those waiting bytes completed before these arrived come first.</returns>
    public IReadOnlyList<FzfTerminalEvent> Decode(ReadOnlySpan<byte> bytes)
    {
        List<FzfTerminalEvent> events = DecodeWaiting();
        buffer.AddRange(bytes);
        lastArrival = timeProvider.GetTimestamp();
        events.AddRange(DecodeWaiting());
        return events;
    }

    /// <summary>Returns the events of waiting bytes whose wait has run out, such as an Escape alone.</summary>
    /// <returns>The events, in order; empty when nothing is due.</returns>
    public IReadOnlyList<FzfTerminalEvent> DecodeExpired() => DecodeWaiting();

    private List<FzfTerminalEvent> DecodeWaiting()
    {
        List<FzfTerminalEvent> events = [];
        waitLimit = null;
        TimeSpan quiet = timeProvider.GetElapsedTime(lastArrival);
        while (buffer.Count > 0 && NextInputOfBuffer(quiet) is ParsedInput input)
        {
            FzfTerminalEvent? terminalEvent = input.ToEvent(CollectionsMarshal.AsSpan(buffer)[..input.Length]);
            if (terminalEvent is not null)
            {
                events.Add(terminalEvent);
            }

            buffer.RemoveRange(0, input.Length);
        }

        return events;
    }

    /// <summary>The input at the front of the buffer, once a terminal's reply that never ends has been kept from filling it.</summary>
    private ParsedInput? NextInputOfBuffer(TimeSpan quiet)
    {
        int excess = TerminalReplyParser.EndlessReportExcess(CollectionsMarshal.AsSpan(buffer));
        buffer.RemoveRange(buffer.Count - excess, excess);
        return NextInput(CollectionsMarshal.AsSpan(buffer), quiet);
    }

    /// <summary>The input at the front of the buffer, or null when it must wait (and <see cref="waitLimit"/> says for how long).</summary>
    private ParsedInput? NextInput(ReadOnlySpan<byte> pending, TimeSpan quiet)
    {
        if (pending[0] != InputFraming.Escape)
        {
            return NextCharacter(pending, quiet);
        }

        TimeSpan? burst = BurstWait(pending);
        if (burst > quiet)
        {
            waitLimit = burst;
            return null;
        }

        return NextEscapeSequence(pending);
    }

    private ParsedInput? NextCharacter(ReadOnlySpan<byte> pending, TimeSpan quiet)
    {
        ParsedInput? character = CharacterParser.Parse(pending);
        if (character is null && quiet < EscapeDelay)
        {
            waitLimit = EscapeDelay;
            return null;
        }

        return character ?? CharacterParser.InvalidByte;
    }

    /// <summary>
    /// How long fzf's read loop goes on waiting for more bytes after the last: at least the default delay
    /// while a CSI or SS3 sequence lacks its final byte, the escape delay after a lone Escape or a partial
    /// UTF-8 character, or null when the bytes so far are complete.
    /// </summary>
    private TimeSpan? BurstWait(ReadOnlySpan<byte> pending)
    {
        if (InputFraming.IncompleteEscape(pending))
        {
            return EscapeDelay > DefaultEscapeDelay ? EscapeDelay : DefaultEscapeDelay;
        }

        return InputFraming.EndsInLoneEscape(pending) || InputFraming.EndsInPartialCharacter(pending) ? EscapeDelay : null;
    }

    /// <summary>
    /// An escape sequence, as fzf's <c>GetChar</c>: an unfinished sequence still waiting after the delay
    /// waits for the next read with no limit, and then gives up only its own bytes, never the new ones.
    /// </summary>
    private ParsedInput? NextEscapeSequence(ReadOnlySpan<byte> pending)
    {
        // Nothing new has come since an unfinished sequence began to wait (pending is never empty, so 0 never matches).
        if (pending.Length == unfinishedLength)
        {
            return null;
        }

        ParsedInput parsed = EscapeSequenceParser.Parse(pending);
        if (unfinishedLength > 0)
        {
            return AfterUnfinishedWait(parsed, pending);
        }

        if (parsed.IsIgnored && InputFraming.StillArriving(pending))
        {
            unfinishedLength = pending.Length;
            return null;
        }

        return WithPaste(parsed, pending);
    }

    /// <summary>The sequence once the read an unfinished sequence waited for has come: if it is still dropped, only the bytes that waited go.</summary>
    private ParsedInput? AfterUnfinishedWait(ParsedInput parsed, ReadOnlySpan<byte> pending)
    {
        int unfinished = unfinishedLength;
        unfinishedLength = 0;
        return parsed.IsIgnored && parsed.Length > unfinished ? ParsedInput.Ignored(unfinished) : WithPaste(parsed, pending);
    }

    private static ParsedInput? WithPaste(ParsedInput parsed, ReadOnlySpan<byte> pending) =>
        parsed.Kind == ParsedInputKind.PasteBegin ? NextPaste(pending) : parsed;

    /// <summary>A bracketed paste once its end has come: fzf reads the text between the brackets as typed keys, delivered here whole.</summary>
    private static ParsedInput? NextPaste(ReadOnlySpan<byte> pending)
    {
        ReadOnlySpan<byte> pasted = pending[6..];
        int end = pasted.IndexOf(PasteEnd);
        if (end < 0)
        {
            return null;
        }

        string text = Encoding.UTF8.GetString(pasted[..end]);
        return ParsedInput.OfEvent(6 + end + PasteEnd.Length, new FzfPasteEvent(text));
    }
}
