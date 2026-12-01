using BluetoothTray.Models;

namespace BluetoothTray.Services;

public static class BluetoothDeviceMatcher
{
    public static PairedBluetoothDevice? FindPairedDevice(
        AudioEndpoint endpoint,
        IReadOnlyCollection<PairedBluetoothDevice> pairedDevices)
    {
        if (endpoint.ContainerId is { } containerId && containerId != Guid.Empty)
        {
            return pairedDevices.FirstOrDefault(device =>
                device.ContainerId == containerId &&
                device.Kind is BluetoothDeviceKind.Audio or BluetoothDeviceKind.Other);
        }

        return FindPairedDevice(endpoint.Name, pairedDevices);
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

        var candidates = pairedDevices
            .Where(device => device.Kind == BluetoothDeviceKind.Audio)
            .Select(device => (Device: device, Name: Normalize(device.Name)))
            .Where(candidate => candidate.Name.Length > 0 &&
                (normalizedEndpoint == candidate.Name ||
                 normalizedEndpoint.Contains(candidate.Name, StringComparison.Ordinal) ||
                 candidate.Name.Contains(normalizedEndpoint, StringComparison.Ordinal)))
            .OrderByDescending(candidate => candidate.Name.Length)
            .ToArray();

        // A name fallback cannot distinguish identically named headsets.
        if (candidates.Length == 0 ||
            (candidates.Length > 1 && candidates[0].Name.Length == candidates[1].Name.Length))
        {
            return null;
        }

        return candidates[0].Device;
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
