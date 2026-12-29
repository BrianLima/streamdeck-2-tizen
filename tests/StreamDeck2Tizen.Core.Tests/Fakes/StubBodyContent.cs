using System.Net;

namespace StreamDeck2Tizen.Core.Tests.Fakes;

public sealed class StubBodyContent(Func<CancellationToken, Task> read) : HttpContent
{
    public bool WasRead { get; private set; }

    public static StubBodyContent Failing(Exception exception) => new(_ => Task.FromException(exception));

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
        SerializeToStreamAsync(stream, context, CancellationToken.None);

    protected override Task SerializeToStreamAsync(
        Stream stream, TransportContext? context, CancellationToken cancellationToken)
    {
        WasRead = true;
        return read(cancellationToken);
    }

    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }
}
