using System.Text;
using System.Threading.Channels;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Preview;

/// <summary>Commands whose output comes when a test sends it, and that end when it says so or when they are killed.</summary>
internal sealed class StagedCommands : IFzfProcessRunner
{
    private readonly Channel<StagedCommand> started = Channel.CreateUnbounded<StagedCommand>();
    private int count;

    /// <summary>Gets how many commands have started.</summary>
    public int Count => Volatile.Read(ref count);

    /// <summary>Waits for the next command to start.</summary>
    public Task<StagedCommand> NextAsync() => started.Reader.ReadAsync().AsTask().WaitAsync(FinderRun.Patience);

    public async Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken)
    {
        StagedCommand command = new(request, cancellationToken);
        Interlocked.Increment(ref count);
        started.Writer.TryWrite(command);
        try
        {
            await foreach (string text in command.Output.Reader.ReadAllAsync(cancellationToken))
            {
                command.Pipe.Add(Encoding.UTF8.GetBytes(text));
            }

            command.Pipe.Complete();
            await command.Reading;
            return FzfProcessResult.Exited(0);
        }
        catch (OperationCanceledException)
        {
            command.Pipe.Complete();
            await command.Reading.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            throw;
        }
        finally
        {
            command.Ended.TrySetResult(cancellationToken.IsCancellationRequested);
        }
    }

    /// <summary>One command.</summary>
    internal sealed class StagedCommand
    {
        public StagedCommand(FzfProcessRequest request, CancellationToken killed)
        {
            Request = request;
            Reading = request.StandardOutputReader!(Pipe, killed);
        }

        public FzfProcessRequest Request { get; }

        public string Text => Request.CommandLine.Arguments[^1];

        public Channel<string> Output { get; } = Channel.CreateUnbounded<string>();

        public PushedStream Pipe { get; } = new();

        public Task Reading { get; }

        public TaskCompletionSource<bool> Ended { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Print(string text) => Output.Writer.TryWrite(text);

        public void Exit() => Output.Writer.TryComplete();

        /// <summary>Waits until the command no longer runs and tells whether it was killed.</summary>
        public Task<bool> IsKilledAsync() => Ended.Task.WaitAsync(FinderRun.Patience);
    }

    /// <summary>A stream that gives the bytes put in it, and ends when it is completed.</summary>
    internal sealed class PushedStream : Stream
    {
        private readonly Channel<byte[]> chunks = Channel.CreateUnbounded<byte[]>();
        private int asked;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <summary>Waits until the reader has asked as many times: the last chunk is taken when it asks again.</summary>
        public async Task WhenReadAsync(int reads)
        {
            while (Volatile.Read(ref asked) < reads)
            {
                await Task.Yield();
            }
        }

        public void Add(byte[] chunk) => chunks.Writer.TryWrite(chunk);

        public void Complete() => chunks.Writer.TryComplete();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref asked);
            if (!await chunks.Reader.WaitToReadAsync(cancellationToken) || !chunks.Reader.TryRead(out byte[]? chunk))
            {
                return 0;
            }

            chunk.CopyTo(buffer);
            return chunk.Length;
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override void Flush() => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
