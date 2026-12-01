using BluetoothTray.Models;

namespace BluetoothTray.Services;

public interface IAudioEndpointSource
{
    IReadOnlyList<AudioEndpoint> GetRenderEndpoints();
}

public interface IPairedBluetoothDeviceSource
{
    IReadOnlyList<PairedBluetoothDevice> GetPairedDevices();
}

public sealed class BluetoothAudioDeviceCatalog(
    IAudioEndpointSource endpointSource,
    IPairedBluetoothDeviceSource pairedDeviceSource)
{
    public IReadOnlyList<BluetoothAudioDevice> GetDevices()
    {
        var pairedDevices = pairedDeviceSource.GetPairedDevices()
            .Where(BluetoothDeviceMatcher.IsAudioDevice)
            .ToArray();
        var endpoints = endpointSource.GetRenderEndpoints();
        var groups = new Dictionary<string, DeviceGroup>(StringComparer.OrdinalIgnoreCase);

        foreach (var endpoint in endpoints)
        {
            var paired = BluetoothDeviceMatcher.FindPairedDevice(endpoint.Name, pairedDevices);
            if (!BluetoothDeviceMatcher.IsBluetoothEndpoint(endpoint.Id, endpoint.Name, pairedDevices))
            {
                continue;
            }

            var id = paired?.Address ?? endpoint.Id;
            if (!groups.TryGetValue(id, out var group))
            {
                group = new DeviceGroup(id, paired?.Name ?? CleanEndpointName(endpoint.Name));
                groups.Add(id, group);
            }

            group.Endpoints.Add(endpoint);
        }

        foreach (var paired in pairedDevices)
        {
            if (!groups.ContainsKey(paired.Address))
            {
                groups.Add(paired.Address, new DeviceGroup(paired.Address, paired.Name));
            }
        }

        return groups.Values
            .Select(group => group.ToDevice())
            .OrderByDescending(device => device.IsDefaultOutput)
            .ThenByDescending(device => device.IsConnected)
            .ThenBy(device => device.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    private static string CleanEndpointName(string name)
    {
        var value = name.Trim();
        var openParen = value.IndexOf('(');
        if (openParen >= 0 && value.EndsWith(')'))
        {
            value = value[(openParen + 1)..^1];
        }

        return value;
    }

    private sealed class DeviceGroup(string id, string name)
    {
        public List<AudioEndpoint> Endpoints { get; } = [];

        public BluetoothAudioDevice ToDevice()
        {
            var orderedEndpoints = Endpoints
                .OrderByDescending(endpoint =>
                    (endpoint.State & WindowsAudioEndpointSource.DeviceStateNotPresent) == 0)
                .ThenByDescending(endpoint => endpoint.IsDefaultOutput)
                .ThenByDescending(endpoint => endpoint.State == WindowsAudioEndpointSource.DeviceStateActive)
                .ThenBy(endpoint => endpoint.Name.Contains("hands-free", StringComparison.OrdinalIgnoreCase))
                .ToArray();

            return new BluetoothAudioDevice(
                id,
                name,
                orderedEndpoints.Select(endpoint => endpoint.Id).ToArray(),
                Endpoints.Any(endpoint => endpoint.State == WindowsAudioEndpointSource.DeviceStateActive),
                Endpoints.Any(endpoint => endpoint.IsDefaultOutput),
                Endpoints.Count > 0 && Endpoints.Any(endpoint =>
                    (endpoint.State & WindowsAudioEndpointSource.DeviceStateNotPresent) == 0));
        }
    }
}
