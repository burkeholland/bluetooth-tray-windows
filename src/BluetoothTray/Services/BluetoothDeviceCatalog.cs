using BluetoothTray.Models;

namespace BluetoothTray.Services;

public interface IAudioEndpointSource
{
    IReadOnlyList<AudioEndpoint> GetRenderEndpoints();
}

public interface IPairedBluetoothDeviceSource
{
    Task<IReadOnlyList<PairedBluetoothDevice>> GetPairedDevicesAsync();
}

public sealed class BluetoothDeviceCatalog(
    IAudioEndpointSource endpointSource,
    IPairedBluetoothDeviceSource pairedDeviceSource)
{
    public async Task<IReadOnlyList<BluetoothDevice>> GetDevicesAsync()
    {
        var discovered = await pairedDeviceSource.GetPairedDevicesAsync().ConfigureAwait(false);
        var pairedDevices = discovered
            .GroupBy(device => device.ContainerId is { } id && id != Guid.Empty
                ? id.ToString("D") : device.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var representative = group.OrderByDescending(device => device.Kind == BluetoothDeviceKind.Audio)
                    .ThenBy(device => device.Kind == BluetoothDeviceKind.Other).First();
                return representative with
                {
                    Id = group.Key,
                    IsConnected = group.Any(device => device.IsConnected == true) ? true :
                        group.All(device => device.IsConnected == false) ? false : null
                };
            }).ToArray();
        var groups = pairedDevices.ToDictionary(
            device => device.Id, device => new DeviceGroup(device), StringComparer.OrdinalIgnoreCase);

        foreach (var endpoint in endpointSource.GetRenderEndpoints())
        {
            var paired = BluetoothDeviceMatcher.FindPairedDevice(endpoint, pairedDevices);
            if (paired is not null)
            {
                groups[paired.Id].Endpoints.Add(endpoint);
            }
        }

        return groups.Values.Select(group => group.ToDevice())
            .OrderByDescending(device => device.IsDefaultOutput)
            .ThenByDescending(device => device.IsConnected == true)
            .ThenBy(device => device.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    private sealed class DeviceGroup(PairedBluetoothDevice paired)
    {
        public List<AudioEndpoint> Endpoints { get; } = [];

        public BluetoothDevice ToDevice()
        {
            var usableEndpoints = Endpoints
                .Where(endpoint => endpoint.State is WindowsAudioEndpointSource.DeviceStateActive or
                    WindowsAudioEndpointSource.DeviceStateUnplugged)
                .OrderByDescending(endpoint => endpoint.State == WindowsAudioEndpointSource.DeviceStateActive)
                .ThenByDescending(endpoint => endpoint.IsDefaultOutput)
                .ThenBy(endpoint => endpoint.Name.Contains("hands-free", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            var audioActive = usableEndpoints.Any(endpoint =>
                endpoint.State == WindowsAudioEndpointSource.DeviceStateActive);

            return new BluetoothDevice(
                paired.Id,
                paired.Name,
                usableEndpoints.Select(endpoint => endpoint.Id).ToArray(),
                audioActive ? true : paired.IsConnected,
                usableEndpoints.Any(endpoint => endpoint.IsDefaultOutput),
                usableEndpoints.Length > 0,
                Endpoints.Count > 0 ? BluetoothDeviceKind.Audio : paired.Kind,
                audioActive);
        }
    }
}
