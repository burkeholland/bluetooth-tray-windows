using BluetoothTray.Models;
using BluetoothTray.Services;

namespace BluetoothTray.Tests;

public sealed class BluetoothAudioSelectionServiceTests
{
    [Fact]
    public void SelectingDisconnectedDeviceConnectsBeforeChangingDefault()
    {
        var controller = new FakeController();
        var service = new BluetoothAudioSelectionService(controller);

        service.Select(Device(["endpoint-1"], connected: false));

        Assert.Equal(
            new[] { "connect:endpoint-1", "default:endpoint-1" },
            controller.Calls);
    }

    [Fact]
    public void SelectingConnectedDeviceOnlyChangesDefault()
    {
        var controller = new FakeController();
        var service = new BluetoothAudioSelectionService(controller);

        service.Select(Device(["endpoint-1"], connected: true));

        Assert.Equal(new[] { "default:endpoint-1" }, controller.Calls);
    }

    [Fact]
    public void UnavailableDeviceFailsWithoutCallingWindowsApis()
    {
        var controller = new FakeController();
        var service = new BluetoothAudioSelectionService(controller);

        var error = Assert.Throws<InvalidOperationException>(
            () => service.Select(Device([], connected: false, available: false)));

        Assert.Contains("unavailable", error.Message);
        Assert.Empty(controller.Calls);
    }

    [Fact]
    public void DisconnectsEveryEndpointExposedForOneDevice()
    {
        var controller = new FakeController();
        var service = new BluetoothAudioSelectionService(controller);

        service.Disconnect(Device(["stereo", "hands-free"], connected: true));

        Assert.Equal(
            new[] { "disconnect:stereo", "disconnect:hands-free" },
            controller.Calls);
    }

    [Fact]
    public void NonAudioDeviceCannotCallAudioApisEvenIfItHasAnEndpoint()
    {
        var controller = new FakeController();
        var service = new BluetoothAudioSelectionService(controller);
        var mouse = Device(["endpoint"], connected: true) with { Kind = BluetoothDeviceKind.Mouse };

        Assert.Throws<InvalidOperationException>(() => service.Select(mouse));
        Assert.Throws<InvalidOperationException>(() => service.Disconnect(mouse));
        Assert.Empty(controller.Calls);
    }

    [Fact]
    public void BluetoothConnectionAloneDoesNotMeanAudioIsActive()
    {
        var controller = new FakeController();
        var service = new BluetoothAudioSelectionService(controller);
        var device = Device(["endpoint"], connected: true) with { IsAudioActive = false };

        service.Select(device);

        Assert.Equal(["connect:endpoint", "default:endpoint"], controller.Calls);
        Assert.Throws<InvalidOperationException>(() => service.Disconnect(device));
    }

    private static BluetoothDevice Device(
        IReadOnlyList<string> endpointIds,
        bool connected,
        bool available = true) =>
        new("device", "Headphones", endpointIds, connected, false, available,
            BluetoothDeviceKind.Audio, connected);

    private sealed class FakeController : IBluetoothAudioController
    {
        public List<string> Calls { get; } = [];

        public void RequestConnection(string endpointId, bool connect) =>
            Calls.Add($"{(connect ? "connect" : "disconnect")}:{endpointId}");

        public void SetDefaultOutput(string endpointId) =>
            Calls.Add($"default:{endpointId}");
    }
}
