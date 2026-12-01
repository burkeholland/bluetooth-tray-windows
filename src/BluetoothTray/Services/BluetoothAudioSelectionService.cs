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
    public void Select(BluetoothDevice device)
    {
        if (!device.CanSelect)
        {
            throw new InvalidOperationException($"{device.Name} is unavailable.");
        }

        var endpointId = GetEndpointId(device);
        if (endpointId is null)
        {
            throw new InvalidOperationException(
                $"{device.Name} does not currently have a Windows audio endpoint.");
        }

        if (!device.IsAudioActive)
        {
            controller.RequestConnection(endpointId, connect: true);
        }

        controller.SetDefaultOutput(endpointId);
    }

    public void Disconnect(BluetoothDevice device)
    {
        if (!device.CanDisconnect)
        {
            throw new InvalidOperationException(
                $"{device.Name} has no active, controllable Windows audio output.");
        }

        foreach (var endpointId in device.EndpointIds)
        {
            controller.RequestConnection(endpointId, connect: false);
        }
    }

    private static string? GetEndpointId(BluetoothDevice device) =>
        device.EndpointIds.FirstOrDefault();
}
