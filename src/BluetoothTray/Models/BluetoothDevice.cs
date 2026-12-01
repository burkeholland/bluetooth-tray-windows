namespace BluetoothTray.Models;

public enum BluetoothDeviceKind
{
    Other,
    Audio,
    Mouse,
    Keyboard,
    KeyboardAndMouse,
    GameController,
    Computer,
    Phone,
    Peripheral
}

public sealed record BluetoothDevice(
    string Id,
    string Name,
    IReadOnlyList<string> EndpointIds,
    bool? IsConnected,
    bool IsDefaultOutput,
    bool IsAvailable,
    BluetoothDeviceKind Kind,
    bool IsAudioActive)
{
    public bool CanSelect => Kind == BluetoothDeviceKind.Audio && IsAvailable && EndpointIds.Count > 0;
    public bool CanDisconnect => CanSelect && IsAudioActive;

    public string TypeLabel => Kind switch
    {
        BluetoothDeviceKind.Audio => "Audio",
        BluetoothDeviceKind.Mouse => "Mouse",
        BluetoothDeviceKind.Keyboard => "Keyboard",
        BluetoothDeviceKind.KeyboardAndMouse => "Keyboard / mouse",
        BluetoothDeviceKind.GameController => "Game controller",
        BluetoothDeviceKind.Computer => "Computer",
        BluetoothDeviceKind.Phone => "Phone",
        BluetoothDeviceKind.Peripheral => "Input device",
        _ => "Bluetooth device"
    };

    public string ConnectionStatus => IsConnected switch
    {
        true => "Connected",
        false => "Disconnected",
        null => "Paired - status unknown"
    };
}

public sealed record AudioEndpoint(
    string Id,
    string Name,
    uint State,
    bool IsDefaultOutput,
    Guid? ContainerId = null);

public sealed record PairedBluetoothDevice(
    string Id,
    string Name,
    BluetoothDeviceKind Kind,
    bool? IsConnected = null,
    Guid? ContainerId = null);
