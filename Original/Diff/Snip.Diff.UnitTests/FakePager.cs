using System.ComponentModel;
using System.Text;

namespace Snip.Diff;

// Stands for pr: it records what it is given and writes it between two lines, the first with the title.
internal sealed class FakePager : IDiffPager
{
    public List<string> Started { get; } = [];

    public int Stopped { get; private set; }

    public int ExitStatus { get; set; }

    public int? StartError { get; set; }

    public string Complaint { get; set; } = string.Empty;

    public Action? OnWrite { get; set; }

    public IDiffPagerRun Start(string program, string title, Action<byte[], int> output, Action<string> error, CancellationToken cancellation)
    {
        if (StartError is { } number)
        {
            throw new Win32Exception(number);
        }

        Started.Add($"{program} -h {title}");
        return new Run(this, title, output, error);
    }

    private sealed class Run(FakePager pager, string title, Action<byte[], int> output, Action<string> error) : IDiffPagerRun
    {
        private readonly MemoryStream input = new();

        public void Write(ReadOnlySpan<byte> bytes)
        {
            pager.OnWrite?.Invoke();
            input.Write(bytes);
        }

        public int Finish()
        {
            byte[] page = [.. Encoding.UTF8.GetBytes($"<{title}>\n"), .. input.ToArray(), .. "<end>\n"u8];

            // In two parts, as a program's output comes, the second starting inside whatever is there.
            output(page[..5], 5);
            output(page[5..], page.Length - 5);
            if (pager.Complaint.Length > 0)
            {
                error(pager.Complaint);
            }

            return pager.ExitStatus;
        }

        public void Dispose() => pager.Stopped++;
    }
}
