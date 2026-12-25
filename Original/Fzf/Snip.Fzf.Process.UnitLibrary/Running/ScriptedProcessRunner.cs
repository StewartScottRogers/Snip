namespace Snip.Fzf.Process.Running;

/// <summary>
/// An <see cref="IFzfProcessRunner"/> for tests: records every request and answers each with the
/// next scripted response, or with exit code 0 and no output when none is left. It starts nothing.
/// </summary>
public sealed class ScriptedProcessRunner : IFzfProcessRunner
{
    private readonly Lock gate = new();
    private readonly List<FzfProcessRequest> requests = [];
    private readonly Queue<Func<CancellationToken, Task<FzfProcessResult>>> responses = new();

    /// <summary>The requests run so far, in the order they arrived.</summary>
    public IReadOnlyList<FzfProcessRequest> Requests
    {
        get
        {
            lock (gate)
            {
                return [.. requests];
            }
        }
    }

    /// <summary>Answers the next unanswered request with <paramref name="result"/>.</summary>
    /// <param name="result">The result to return. Its standard output is fed to a streaming reader when the request streams.</param>
    /// <returns>This runner, to chain more responses.</returns>
    public ScriptedProcessRunner Respond(FzfProcessResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return Enqueue(_ => Task.FromResult(result));
    }

    /// <summary>Makes the next unanswered request run until it is cancelled, as a command that never ends would.</summary>
    /// <returns>This runner, to chain more responses.</returns>
    public ScriptedProcessRunner RespondUntilCancelled() => Enqueue(WaitUntilCancelledAsync);

    /// <inheritdoc/>
    public async Task<FzfProcessResult> RunAsync(FzfProcessRequest request, CancellationToken cancellationToken)
    {
        FzfProcessRequestRules.ThrowIfInvalid(request);
        cancellationToken.ThrowIfCancellationRequested();
        Func<CancellationToken, Task<FzfProcessResult>> response;
        lock (gate)
        {
            requests.Add(request);
            response = responses.Count > 0 ? responses.Dequeue() : _ => Task.FromResult(FzfProcessResult.Exited(0));
        }

        FzfProcessResult result = await response(cancellationToken).ConfigureAwait(false);
        FzfProcessResult delivered = await DeliverAsync(request, result, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return delivered;
    }

    private static async Task<FzfProcessResult> WaitUntilCancelledAsync(CancellationToken cancellationToken)
    {
        TaskCompletionSource cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using (cancellationToken.Register(cancelled.SetResult))
        {
            await cancelled.Task.ConfigureAwait(false);
        }

        throw new OperationCanceledException(cancellationToken);
    }

    private static async Task<FzfProcessResult> DeliverAsync(FzfProcessRequest request, FzfProcessResult result, CancellationToken cancellationToken)
    {
        if (request.StandardOutput == FzfOutputMode.Stream)
        {
            using MemoryStream output = new(result.StandardOutput.ToArray(), writable: false);
            await request.StandardOutputReader!(output, cancellationToken).ConfigureAwait(false);
        }

        return result with
        {
            StandardOutput = request.StandardOutput == FzfOutputMode.Capture ? result.StandardOutput : ReadOnlyMemory<byte>.Empty,
            StandardError = request.StandardError == FzfOutputMode.Capture ? result.StandardError : ReadOnlyMemory<byte>.Empty,
        };
    }

    private ScriptedProcessRunner Enqueue(Func<CancellationToken, Task<FzfProcessResult>> response)
    {
        lock (gate)
        {
            responses.Enqueue(response);
        }

        return this;
    }
}
