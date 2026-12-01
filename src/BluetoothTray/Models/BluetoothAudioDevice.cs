namespace BluetoothTray.Models;

public sealed record BluetoothAudioDevice(
    string Id,
    string Name,
    IReadOnlyList<string> EndpointIds,
    bool IsConnected,
    bool IsDefaultOutput,
    bool IsAvailable);

public sealed record AudioEndpoint(
    string Id,
    string Name,
    uint State,
    bool IsDefaultOutput);

public sealed record PairedBluetoothDevice(
    string Address,
    string Name,
    uint ClassOfDevice);
