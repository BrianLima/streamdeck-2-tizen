using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace StreamDeck2Tizen.Core.Tv;

public sealed record TvAddress(IPAddress Ip, PhysicalAddress? Mac, string DisplayName)
{
    private const int Ipv4PartCount = 4;
    private const int MacByteCount = 6;

    public static TvAddress Parse(string? ip, string? mac, string? displayName)
    {
        var address = ParseIp(ip);

        return new TvAddress(
            address,
            ParseMac(mac),
            string.IsNullOrWhiteSpace(displayName) ? address.ToString() : displayName);
    }

    private static IPAddress ParseIp(string? ip)
    {
        var text = ip?.Trim() ?? string.Empty;
        var parts = text.Split('.');

        if (parts.Length == Ipv4PartCount
            && !parts.Any(HasLeadingZero)
            && IPAddress.TryParse(text, out var address)
            && address.AddressFamily == AddressFamily.InterNetwork)
        {
            return address;
        }

        throw new ArgumentException(
            $"'{ip}' is not a valid TV IP address. Use four numbers from 0 to 255 without leading zeros, such as 192.168.1.20.",
            nameof(ip));
    }

    private static bool HasLeadingZero(string part) => part.Length > 1 && part[0] == '0';

    private static PhysicalAddress? ParseMac(string? mac)
    {
        if (string.IsNullOrWhiteSpace(mac))
        {
            return null;
        }

        var digits = mac.Trim().Replace(":", string.Empty).Replace("-", string.Empty).ToUpperInvariant();

        if (PhysicalAddress.TryParse(digits, out var address) && address.GetAddressBytes().Length == MacByteCount)
        {
            return address;
        }

        throw new ArgumentException(
            $"'{mac}' is not a valid TV MAC address. Use 12 hex digits, such as AA:BB:CC:DD:EE:FF, or leave it empty.",
            nameof(mac));
    }
}
