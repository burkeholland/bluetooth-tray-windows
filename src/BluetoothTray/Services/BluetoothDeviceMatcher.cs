using BluetoothTray.Models;

namespace BluetoothTray.Services;

public static class BluetoothDeviceMatcher
{
    private const uint AudioVideoMajorClass = 0x0400;
    private const uint MajorClassMask = 0x1F00;

    public static bool IsAudioDevice(PairedBluetoothDevice device) =>
        (device.ClassOfDevice & MajorClassMask) == AudioVideoMajorClass;

    public static bool IsBluetoothEndpoint(
        string endpointId,
        string endpointName,
        IReadOnlyCollection<PairedBluetoothDevice> pairedDevices)
    {
        if (endpointId.Contains("BTH", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return FindPairedDevice(endpointName, pairedDevices) is not null;
    }

    public static PairedBluetoothDevice? FindPairedDevice(
        string endpointName,
        IReadOnlyCollection<PairedBluetoothDevice> pairedDevices)
    {
        var normalizedEndpoint = Normalize(endpointName);
        if (normalizedEndpoint.Length == 0)
        {
            return null;
        }

        return pairedDevices
            .Where(IsAudioDevice)
            .Select(device => (Device: device, Name: Normalize(device.Name)))
            .Where(candidate => candidate.Name.Length > 0 &&
                (normalizedEndpoint == candidate.Name ||
                 normalizedEndpoint.Contains(candidate.Name, StringComparison.Ordinal) ||
                 candidate.Name.Contains(normalizedEndpoint, StringComparison.Ordinal)))
            .OrderByDescending(candidate => candidate.Name.Length)
            .Select(candidate => candidate.Device)
            .FirstOrDefault();
    }

    public static string Normalize(string name)
    {
        var normalized = name.Trim();
        string[] prefixes = ["Headphones (", "Headset (", "Speakers ("];
        foreach (var prefix in prefixes)
        {
            if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                normalized.EndsWith(')'))
            {
                normalized = normalized[prefix.Length..^1];
                break;
            }
        }

        string[] suffixes = [" Stereo", " Hands-Free AG Audio", " Hands-Free"];
        foreach (var suffix in suffixes)
        {
            if (normalized.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized[..^suffix.Length];
            }
        }

        return string.Join(' ', normalized.Split(
            (char[]?)null,
            StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
    }
}
