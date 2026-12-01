using BluetoothTray.Models;

namespace BluetoothTray.Services;

public interface IBluetoothAudioController
{
    void RequestConnection(string endpointId, bool connect);
    void SetDefaultOutput(string endpointId);
}

public sealed class BluetoothAudioSelectionService(
    IBluetoothAudioController controller)
{
    public void Select(BluetoothAudioDevice device)
    {
        if (!device.IsAvailable)
        {
            throw new InvalidOperationException($"{device.Name} is unavailable.");
        }

        var endpointId = GetEndpointId(device);
        if (endpointId is null)
        {
            throw new InvalidOperationException(
                $"{device.Name} does not currently have a Windows audio endpoint.");
        }

        if (!device.IsConnected)
        {
            controller.RequestConnection(endpointId, connect: true);
        }

        controller.SetDefaultOutput(endpointId);
    }

    public void Disconnect(BluetoothAudioDevice device)
    {
        if (device.EndpointIds.Count == 0)
        {
            throw new InvalidOperationException(
                $"{device.Name} does not currently have a Windows audio endpoint.");
        }

        foreach (var endpointId in device.EndpointIds)
        {
            controller.RequestConnection(endpointId, connect: false);
        }
    }

    private static string? GetEndpointId(BluetoothAudioDevice device) =>
        device.EndpointIds.FirstOrDefault();
}
