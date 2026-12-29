using StreamDeck2Tizen.Core.Remote;

namespace StreamDeck2Tizen.Core.Tests.Fakes;

public sealed class ScriptedRemoteChannel(params string[] incoming) : IRemoteChannel
{
    private readonly Queue<string> unread = new(incoming);
    private readonly List<string> sentTexts = [];

    public Exception? ConnectFailure { get; init; }

    public Exception? SendFailure { get; init; }

    public Exception? FailureAfterLastMessage { get; init; }

    public Exception? DisposeFailure { get; init; }

    public bool NeverConnects { get; init; }

    public bool NeverFinishesSending { get; init; }

    public Uri? ConnectedUri { get; private set; }

    public IReadOnlyList<string> SentTexts => sentTexts;

    public bool IsDisposed { get; private set; }

    public Task ConnectAsync(Uri uri, CancellationToken ct)
    {
        ConnectedUri = uri;
        return Finish(NeverConnects, ConnectFailure, ct);
    }

    public Task SendAsync(string text, CancellationToken ct)
    {
        sentTexts.Add(text);
        return Finish(NeverFinishesSending, SendFailure, ct);
    }

    public Task<string> ReceiveAsync(CancellationToken ct)
    {
        if (unread.TryDequeue(out var message))
        {
            return Task.FromResult(message);
        }

        return FailureAfterLastMessage is null
            ? UntilCanceled(ct)
            : Task.FromException<string>(FailureAfterLastMessage);
    }

    public ValueTask DisposeAsync()
    {
        IsDisposed = true;
        return DisposeFailure is null ? ValueTask.CompletedTask : ValueTask.FromException(DisposeFailure);
    }

    private static Task Finish(bool never, Exception? failure, CancellationToken ct)
    {
        if (never)
        {
            return UntilCanceled(ct);
        }

        return failure is null ? Task.CompletedTask : Task.FromException(failure);
    }

    private static Task<string> UntilCanceled(CancellationToken ct) =>
        new TaskCompletionSource<string>().Task.WaitAsync(ct);
}
