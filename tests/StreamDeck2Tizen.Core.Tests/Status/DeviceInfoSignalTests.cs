using System.Net;
using System.Net.Http.Headers;
using StreamDeck2Tizen.Core.Status;
using StreamDeck2Tizen.Core.Tests.Fakes;

namespace StreamDeck2Tizen.Core.Tests.Status;

public sealed class DeviceInfoSignalTests
{
    private const string OnBody = """{"device":{"PowerState":"on"}}""";

    private static readonly IPAddress Tv = IPAddress.Parse("192.168.1.20");

    private static Task<DeviceInfoReading> Read(StubHttpHandler handler, CancellationToken ct = default) =>
        new DeviceInfoSignal(new HttpClient(handler)).ReadAsync(Tv, ct);

    [Fact]
    public async Task Requests_the_device_info_endpoint()
    {
        var handler = StubHttpHandler.Responding(HttpStatusCode.OK, OnBody);

        await Read(handler);

        Assert.Equal("http://192.168.1.20:8001/api/v2/", Assert.Single(handler.RequestUris).AbsoluteUri);
    }

    [Fact]
    public async Task Ok_response_reports_the_power_state() =>
        Assert.Equal(DeviceInfoReading.ReportsOn, await Read(StubHttpHandler.Responding(HttpStatusCode.OK, OnBody)));

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task Error_status_answers_without_power_state_and_leaves_the_body_unread(HttpStatusCode status)
    {
        var body = StubBodyContent.Failing(new IOException());

        var reading = await Read(StubHttpHandler.Responding(status, body));

        Assert.Equal(DeviceInfoReading.AnswersWithoutPowerState, reading);
        Assert.False(body.WasRead);
    }

    [Fact]
    public async Task Connection_failure_is_no_answer() =>
        Assert.Equal(DeviceInfoReading.NoAnswer, await Read(StubHttpHandler.Throwing(new HttpRequestException())));

    [Fact]
    public async Task Timeout_before_headers_is_no_answer() =>
        Assert.Equal(DeviceInfoReading.NoAnswer, await Read(StubHttpHandler.Throwing(new TaskCanceledException())));

    [Fact]
    public async Task Body_connection_failure_still_counts_as_an_answer() =>
        await AssertAnswered(StubBodyContent.Failing(new IOException()));

    [Fact]
    public async Task Body_request_failure_still_counts_as_an_answer() =>
        await AssertAnswered(StubBodyContent.Failing(new HttpRequestException()));

    [Fact]
    public async Task Body_timeout_still_counts_as_an_answer() =>
        await AssertAnswered(StubBodyContent.Failing(new TaskCanceledException()));

    [Fact]
    public async Task Unknown_body_charset_still_counts_as_an_answer()
    {
        var content = new StringContent(OnBody);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/json; charset=nonsense");

        await AssertAnswered(content);
    }

    [Fact]
    public async Task Caller_cancellation_before_the_request_propagates()
    {
        var handler = new StubHttpHandler(ct => Task.FromCanceled<HttpResponseMessage>(ct));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Read(handler, new CancellationToken(true)));
    }

    [Fact]
    public async Task Caller_cancellation_while_waiting_for_headers_propagates()
    {
        using var caller = new CancellationTokenSource();
        var handler = new StubHttpHandler(async ct =>
        {
            caller.Cancel();
            await Task.FromCanceled(ct);
            return new HttpResponseMessage();
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Read(handler, caller.Token));
    }

    [Fact]
    public async Task Caller_cancellation_while_reading_the_body_propagates() =>
        await AssertCancellationDuringBodyPropagates(ct => Task.FromCanceled(ct));

    [Fact]
    public async Task Caller_cancellation_surfacing_as_a_broken_body_propagates() =>
        await AssertCancellationDuringBodyPropagates(_ => Task.FromException(new IOException()));

    private static async Task AssertAnswered(HttpContent content) =>
        Assert.Equal(
            DeviceInfoReading.AnswersWithoutPowerState,
            await Read(StubHttpHandler.Responding(HttpStatusCode.OK, content)));

    private static async Task AssertCancellationDuringBodyPropagates(Func<CancellationToken, Task> fail)
    {
        using var caller = new CancellationTokenSource();
        var body = new StubBodyContent(ct =>
        {
            caller.Cancel();
            return fail(ct);
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Read(StubHttpHandler.Responding(HttpStatusCode.OK, body), caller.Token));
    }
}
