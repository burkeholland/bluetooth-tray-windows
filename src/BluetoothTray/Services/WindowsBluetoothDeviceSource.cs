using BluetoothTray.Models;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using NativeBluetoothDevice = Windows.Devices.Bluetooth.BluetoothDevice;

namespace BluetoothTray.Services;

public sealed class WindowsBluetoothDeviceSource : IPairedBluetoothDeviceSource
{
    private static readonly string[] Properties =
    [
        "System.Devices.Aep.ContainerId",
        "System.Devices.Aep.DeviceAddress",
        "System.Devices.Aep.IsConnected",
        "System.Devices.Aep.Category",
        "System.Devices.Aep.Bluetooth.Cod.Major",
        "System.Devices.Aep.Bluetooth.Cod.Minor",
        "System.Devices.Aep.Bluetooth.Le.Appearance.Category",
        "System.Devices.Aep.Bluetooth.Le.Appearance.Subcategory"
    ];

    public async Task<IReadOnlyList<PairedBluetoothDevice>> GetPairedDevicesAsync()
    {
        // Enumeration reads cached pairing metadata; never open a Bluetooth/GATT
        // device here, since opening one can initiate a connection.
        var selector = $"({NativeBluetoothDevice.GetDeviceSelectorFromPairingState(true)}) OR " +
            $"({BluetoothLEDevice.GetDeviceSelectorFromPairingState(true)})";
        var devices = await DeviceInformation.FindAllAsync(
            selector, Properties, DeviceInformationKind.AssociationEndpoint);

        return devices.Where(device => device.Pairing.IsPaired).Select(device =>
        {
            var properties = device.Properties;
            var containerId = Read<Guid>(properties, "System.Devices.Aep.ContainerId");
            if (containerId == Guid.Empty)
            {
                containerId = null;
            }

            var address = properties.GetValueOrDefault("System.Devices.Aep.DeviceAddress") as string;
            var id = containerId?.ToString("D") ??
                (string.IsNullOrWhiteSpace(address) ? device.Id : address);
            var categories = properties.GetValueOrDefault("System.Devices.Aep.Category") as string[] ?? [];
            var kind = BluetoothDeviceClassifier.GetKind(
                categories,
                Read<ushort>(properties, "System.Devices.Aep.Bluetooth.Cod.Major"),
                Read<ushort>(properties, "System.Devices.Aep.Bluetooth.Cod.Minor"),
                Read<ushort>(properties, "System.Devices.Aep.Bluetooth.Le.Appearance.Category"),
                Read<ushort>(properties, "System.Devices.Aep.Bluetooth.Le.Appearance.Subcategory"));

            return new PairedBluetoothDevice(
                id,
                string.IsNullOrWhiteSpace(device.Name) ? "Unnamed Bluetooth device" : device.Name,
                kind,
                Read<bool>(properties, "System.Devices.Aep.IsConnected"),
                containerId);
        }).ToArray();
    }

    private static T? Read<T>(IReadOnlyDictionary<string, object> properties, string key)
        where T : struct =>
        properties.TryGetValue(key, out var value) && value is T typed ? typed : null;
}
