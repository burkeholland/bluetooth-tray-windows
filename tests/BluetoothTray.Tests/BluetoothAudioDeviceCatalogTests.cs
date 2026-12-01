using BluetoothTray.Models;
using BluetoothTray.Services;

namespace BluetoothTray.Tests;

public sealed class BluetoothAudioDeviceCatalogTests
{
    [Fact]
    public void GroupsEndpointsAndOrdersDefaultThenConnectedThenUnavailable()
    {
        var paired = new[]
        {
            Device("Studio Pair", "01"),
            Device("Travel Speaker", "02")
        };
        var endpoints = new[]
        {
            new AudioEndpoint("studio-handsfree", "Headset (Studio Pair Hands-Free)", 1, false),
            new AudioEndpoint("studio-stereo", "Headphones (Studio Pair Stereo)", 1, true),
            new AudioEndpoint(@"BTHENUM\DEV_0001", "Kitchen Speaker", 1, false)
        };
        var catalog = new BluetoothAudioDeviceCatalog(
            new FakeEndpointSource(endpoints),
            new FakePairedDeviceSource(paired));

        var devices = catalog.GetDevices();

        Assert.Equal(["01", "BTHENUM\\DEV_0001", "02"], devices.Select(device => device.Id));
        Assert.Equal("Studio Pair", devices[0].Name);
        Assert.True(devices[0].IsDefaultOutput);
        Assert.True(devices[0].IsConnected);
        Assert.Equal(
            new[] { "studio-stereo", "studio-handsfree" },
            devices[0].EndpointIds);
        Assert.False(devices[2].IsAvailable);
        Assert.Empty(devices[2].EndpointIds);
    }

    [Fact]
    public void IgnoresNonBluetoothAudioEndpoints()
    {
        var catalog = new BluetoothAudioDeviceCatalog(
            new FakeEndpointSource([
                new AudioEndpoint(@"USB\VID_1234", "USB headset", 1, true)
            ]),
            new FakePairedDeviceSource([]));

        Assert.Empty(catalog.GetDevices());
    }

    private static PairedBluetoothDevice Device(string name, string address) =>
        new(address, name, 0x0400);

    private sealed class FakeEndpointSource(IReadOnlyList<AudioEndpoint> endpoints)
        : IAudioEndpointSource
    {
        public IReadOnlyList<AudioEndpoint> GetRenderEndpoints() => endpoints;
    }

    private sealed class FakePairedDeviceSource(IReadOnlyList<PairedBluetoothDevice> devices)
        : IPairedBluetoothDeviceSource
    {
        public IReadOnlyList<PairedBluetoothDevice> GetPairedDevices() => devices;
    }
}
