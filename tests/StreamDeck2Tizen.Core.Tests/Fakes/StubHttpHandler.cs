using System.Net;

namespace StreamDeck2Tizen.Core.Tests.Fakes;

public sealed class StubHttpHandler(Func<CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    private readonly List<Uri> requestUris = [];

    public IReadOnlyList<Uri> RequestUris => requestUris;

    public static StubHttpHandler Responding(HttpStatusCode status, string body) =>
        Responding(status, new StringContent(body));

    public static StubHttpHandler Responding(HttpStatusCode status, HttpContent content) =>
        new(_ => Task.FromResult(new HttpResponseMessage(status) { Content = content }));

    public static StubHttpHandler Throwing(Exception exception) =>
        new(_ => Task.FromException<HttpResponseMessage>(exception));

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        requestUris.Add(request.RequestUri!);
        return respond(cancellationToken);
    }
}
