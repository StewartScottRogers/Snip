using System.Collections.ObjectModel;
using Snip.Fzf.Filter;

namespace Snip.Fzf.Session.Items;

/// <summary>
/// The live finder's items, translated from fzf 0.76.0's <c>ChunkList</c> (<c>src/chunklist.go</c>): an append-only,
/// thread-safe list that the reader adds whole chunks of records to while matchers read stable snapshots of it.
/// </summary>
/// <remarks>
/// Items are written only into slots past the end every earlier snapshot sees, and a store that must grow or drop the
/// records <c>--tail</c> no longer keeps copies into a new array, so a snapshot never changes after it is taken.
/// </remarks>
/// <param name="settings">How items are matched, shown and printed, and the <c>--header-lines</c>, <c>--tail</c> and <c>--tac</c> the store applies.</param>
public sealed class FzfItemStore(FzfFilterSettings settings)
{
    private FzfFilterSettings settings = settings ?? throw new ArgumentNullException(nameof(settings));
    private readonly Lock gate = new();
    private FzfCarriedColour carried = FzfCarriedColour.None;
    private FzfSessionItem[] header = [];
    private int headerCount;
    private FzfSessionItem[] candidates = [];
    private int firstCandidate;
    private int candidateEnd;
    private int readCount;

    /// <summary>
    /// Returns an empty store with the same settings for a reload's records. As in fzf, whose reload clears the list but not the
    /// colour state, the colours the last record read left open under <c>--ansi</c> carry on into its first record.
    /// </summary>
    /// <returns>The store.</returns>
    public FzfItemStore ForReload()
    {
        lock (gate)
        {
            return new FzfItemStore(settings) { carried = carried };
        }
    }

    /// <summary>Appends one chunk of records, each becoming the next item; a snapshot sees all of the chunk or none of it.</summary>
    /// <param name="records">The records, in input order, each without its delimiter.</param>
    /// <returns>How many records have been read, header lines included, once the chunk is in.</returns>
    public int AppendChunk(IReadOnlyList<byte[]> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        lock (gate)
        {
            FzfCarriedColour next = carried;
            List<FzfSessionItem> items = new(records.Count);
            foreach (byte[] record in records)
            {
                items.Add(FzfSessionItem.Create(readCount + items.Count, record, settings, ref next));
            }

            carried = next;
            foreach (FzfSessionItem item in items)
            {
                AppendItem(item);
            }

            readCount += items.Count;
            DropRecordsBeforeTail();
            return readCount;
        }
    }

    /// <summary>
    /// Changes the settings of the items read so far and of those still to come: other <c>--header-lines</c> split the
    /// header from the candidates again, and another <c>--with-nth</c> builds every item again, the first from no colour. Snapshots already
    /// taken stay as they were.
    /// </summary>
    /// <param name="changed">The settings from now on.</param>
    public void Change(FzfFilterSettings changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        lock (gate)
        {
            bool showsOtherText = !ReferenceEquals(changed.WithNth, settings.WithNth) || !ReferenceEquals(changed.WithNthTemplate, settings.WithNthTemplate);
            FzfSessionItem[] items = [.. header.Take(headerCount), .. candidates.Take(firstCandidate..candidateEnd)];
            settings = changed;
            if (showsOtherText)
            {
                items = BuiltAgain(items);
            }

            (header, headerCount, candidates, firstCandidate, candidateEnd) = ([], 0, [], 0, 0);
            foreach (FzfSessionItem item in items)
            {
                AppendItem(item);
            }

            DropRecordsBeforeTail();
        }
    }

    /// <summary>Takes a stable view of the items read so far.</summary>
    /// <returns>The snapshot.</returns>
    public FzfItemSnapshot Snapshot()
    {
        lock (gate)
        {
            return new FzfItemSnapshot(
                View(header, 0, headerCount),
                View(candidates, firstCandidate, candidateEnd - firstCandidate),
                readCount,
                settings);
        }
    }

    private static ReadOnlyCollection<FzfSessionItem> View(FzfSessionItem[] items, int offset, int count) =>
        new(new ArraySegment<FzfSessionItem>(items, offset, count));

    // fzf builds again only the records it still has, the first from no colour, so nothing carries on over those --tail dropped.
    private FzfSessionItem[] BuiltAgain(FzfSessionItem[] items)
    {
        FzfSessionItem[] built = new FzfSessionItem[items.Length];
        int followingIndex = 0;
        carried = FzfCarriedColour.None;
        for (int position = 0; position < items.Length; position++)
        {
            FzfSessionItem item = items[position];
            carried = item.Index == followingIndex ? carried : FzfCarriedColour.None;
            built[position] = item.ShownWith(settings, ref carried);
            followingIndex = item.Index + 1;
        }

        return built;
    }

    private void AppendItem(FzfSessionItem item)
    {
        if (item.Index < settings.HeaderLines)
        {
            header = WithRoomFor(header, headerCount);
            header[headerCount++] = item;
            return;
        }

        candidates = WithRoomFor(candidates, candidateEnd);
        candidates[candidateEnd++] = item;
    }

    // A full array is copied into a larger one, so the slots an earlier snapshot sees are never written again.
    private static FzfSessionItem[] WithRoomFor(FzfSessionItem[] items, int count)
    {
        if (count < items.Length)
        {
            return items;
        }

        FzfSessionItem[] larger = new FzfSessionItem[Math.Max(16, items.Length * 2)];
        Array.Copy(items, larger, count);
        return larger;
    }

    // --tail keeps only the candidates among the last records read; the dropped ones are released once they outnumber the kept.
    private void DropRecordsBeforeTail()
    {
        if (settings.Tail is not int tail)
        {
            return;
        }

        firstCandidate = Math.Max(firstCandidate, candidateEnd - tail);
        if (firstCandidate < tail)
        {
            return;
        }

        int keptCount = candidateEnd - firstCandidate;
        FzfSessionItem[] kept = new FzfSessionItem[Math.Max(16, keptCount * 2)];
        Array.Copy(candidates, firstCandidate, kept, 0, keptCount);
        candidates = kept;
        firstCandidate = 0;
        candidateEnd = keptCount;
    }
}
