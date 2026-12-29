using System.Text.Json;

namespace StreamDeck2Tizen.Core.Status;

public static class DeviceInfoParser
{
    private const string DeviceProperty = "device";
    private const string PowerStateProperty = "PowerState";
    private const string OnValue = "on";
    private const string StandbyValue = "standby";

    public static DeviceInfoReading Parse(string body)
    {
        var powerState = ReadPowerState(body);

        if (string.Equals(powerState, OnValue, StringComparison.OrdinalIgnoreCase))
        {
            return DeviceInfoReading.ReportsOn;
        }

        return string.Equals(powerState, StandbyValue, StringComparison.OrdinalIgnoreCase)
            ? DeviceInfoReading.ReportsStandby
            : DeviceInfoReading.AnswersWithoutPowerState;
    }

    private static string? ReadPowerState(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);

            return TryGetMember(document.RootElement, DeviceProperty, out var device)
                && TryGetMember(device, PowerStateProperty, out var powerState)
                && powerState.ValueKind == JsonValueKind.String
                    ? powerState.GetString()
                    : null;
        }
        // System.Text.Json reports broken Unicode as ArgumentException or InvalidOperationException.
        catch (Exception e) when (e is JsonException or ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    private static bool TryGetMember(JsonElement element, string name, out JsonElement member)
    {
        member = default;
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out member);
    }
}
