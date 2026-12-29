using System.Net;

namespace StreamDeck2Tizen.Core.Status;

public sealed class DeviceInfoSignal(HttpClient http) : IDeviceInfoSignal
{
    private const string DeviceInfoPath = "/api/v2/";

    public async Task<DeviceInfoReading> ReadAsync(IPAddress tv, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TvTimings.StatusProbeTimeout);

        using var response = await RequestAsync(tv, ct, timeout.Token);

        if (response is null)
        {
            return DeviceInfoReading.NoAnswer;
        }

        return response.IsSuccessStatusCode
            ? await ReadBodyAsync(response.Content, ct, timeout.Token)
            : DeviceInfoReading.AnswersWithoutPowerState;
    }

    private async Task<HttpResponseMessage?> RequestAsync(IPAddress tv, CancellationToken caller, CancellationToken limited)
    {
        var endpoint = new UriBuilder(Uri.UriSchemeHttp, tv.ToString(), TvPorts.DeviceInfoHttp, DeviceInfoPath).Uri;

        try
        {
            return await http.GetAsync(endpoint, HttpCompletionOption.ResponseHeadersRead, limited);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
        {
            caller.ThrowIfCancellationRequested();
            return null;
        }
    }

    private static async Task<DeviceInfoReading> ReadBodyAsync(
        HttpContent content, CancellationToken caller, CancellationToken limited)
    {
        try
        {
            return DeviceInfoParser.Parse(await content.ReadAsStringAsync(limited));
        }
        // InvalidOperationException: the response names a charset .NET does not know.
        catch (Exception e) when (e is HttpRequestException or IOException
            or OperationCanceledException or InvalidOperationException)
        {
            caller.ThrowIfCancellationRequested();
            return DeviceInfoReading.AnswersWithoutPowerState;
        }
    }
}
