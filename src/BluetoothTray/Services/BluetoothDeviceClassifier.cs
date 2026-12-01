using BluetoothTray.Models;

namespace BluetoothTray.Services;

public static class BluetoothDeviceClassifier
{
    public static BluetoothDeviceKind GetKind(
        IReadOnlyList<string> categories,
        ushort? majorClass = null,
        ushort? minorClass = null,
        ushort? appearanceCategory = null,
        ushort? appearanceSubcategory = null)
    {
        bool HasCategory(string name) => categories.Any(category =>
            category.Equals(name, StringComparison.OrdinalIgnoreCase) ||
            category.StartsWith(name + ".", StringComparison.OrdinalIgnoreCase));

        if (HasCategory("Audio") || HasCategory("Communication.Headset") || majorClass == 4)
        {
            return BluetoothDeviceKind.Audio;
        }

        var mouse = HasCategory("Input.Mouse");
        var keyboard = HasCategory("Input.Keyboard");
        if (mouse || keyboard)
        {
            return mouse && keyboard ? BluetoothDeviceKind.KeyboardAndMouse :
                mouse ? BluetoothDeviceKind.Mouse : BluetoothDeviceKind.Keyboard;
        }

        if (HasCategory("Input.Gaming"))
        {
            return BluetoothDeviceKind.GameController;
        }

        // Bluetooth LE appearance 15 is HID; classic peripheral minor bits
        // 4 and 5 indicate keyboard and pointing-device capabilities.
        if (appearanceCategory == 15)
        {
            return appearanceSubcategory switch
            {
                1 => BluetoothDeviceKind.Keyboard,
                2 => BluetoothDeviceKind.Mouse,
                3 or 4 => BluetoothDeviceKind.GameController,
                _ => BluetoothDeviceKind.Peripheral
            };
        }

        return majorClass switch
        {
            1 => BluetoothDeviceKind.Computer,
            2 => BluetoothDeviceKind.Phone,
            5 => (minorClass.GetValueOrDefault() & 0x30) switch
            {
                0x10 => BluetoothDeviceKind.Keyboard,
                0x20 => BluetoothDeviceKind.Mouse,
                0x30 => BluetoothDeviceKind.KeyboardAndMouse,
                _ => BluetoothDeviceKind.Peripheral
            },
            _ => BluetoothDeviceKind.Other
        };
    }
}
