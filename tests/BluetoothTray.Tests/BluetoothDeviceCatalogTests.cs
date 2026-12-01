using BluetoothTray.Models;
using BluetoothTray.Services;

namespace BluetoothTray.Tests;

public sealed class BluetoothDeviceCatalogTests
{
    [Fact]
    public async Task GroupsEndpointsAndOrdersDefaultThenConnectedThenUnavailable()
    {
        var paired = new[]
        {
            Device("Studio Pair", "01"),
            Device("Travel Speaker", "02"),
            Device("Kitchen Speaker", "03")
        };
        var endpoints = new[]
        {
            new AudioEndpoint("studio-handsfree", "Headset (Studio Pair Hands-Free)", 1, false),
            new AudioEndpoint("studio-stereo", "Headphones (Studio Pair Stereo)", 1, true),
            new AudioEndpoint(@"BTHENUM\DEV_0001", "Kitchen Speaker", 1, false)
        };
        var catalog = new BluetoothDeviceCatalog(
            new FakeEndpointSource(endpoints),
            new FakePairedDeviceSource(paired));

        var devices = await catalog.GetDevicesAsync();

        Assert.Equal(["01", "03", "02"], devices.Select(device => device.Id));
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
    public async Task IgnoresNonBluetoothAudioEndpoints()
    {
        var catalog = new BluetoothDeviceCatalog(
            new FakeEndpointSource([
                new AudioEndpoint(@"USB\VID_1234", "USB headset", 1, false),
                new AudioEndpoint("monitor", "Generic Monitor", 1, false),
                new AudioEndpoint("remote", "Remote Audio", 1, true)
            ]),
            new FakePairedDeviceSource([]));

        Assert.Empty(await catalog.GetDevicesAsync());
    }

    [Fact]
    public async Task IncludesLeMouseAndMergesDualModeAudioByContainer()
    {
        var containerId = Guid.NewGuid();
        var catalog = new BluetoothDeviceCatalog(
            new FakeEndpointSource([]),
            new FakePairedDeviceSource([
                new("classic", "Sonos Ace", BluetoothDeviceKind.Audio, false, containerId),
                new("le", "Sonos Ace", BluetoothDeviceKind.Other, true, containerId),
                new("mouse", "Pebble M350s", BluetoothDeviceKind.Mouse, true)
            ]));

        var devices = await catalog.GetDevicesAsync();

        Assert.Equal(2, devices.Count);
        var mouse = Assert.Single(devices, device => device.Kind == BluetoothDeviceKind.Mouse);
        Assert.True(mouse.IsConnected);
        Assert.False(mouse.CanSelect);
        Assert.False(mouse.CanDisconnect);
        var audio = Assert.Single(devices, device => device.Kind == BluetoothDeviceKind.Audio);
        Assert.True(audio.IsConnected);
        Assert.False(audio.IsAudioActive);
        Assert.False(audio.CanSelect);
        Assert.False(audio.CanDisconnect);
    }

    [Fact]
    public async Task MatchesRenamedAudioByContainerAndIgnoresDisabledEndpoints()
    {
        var containerId = Guid.NewGuid();
        var catalog = new BluetoothDeviceCatalog(
            new FakeEndpointSource([
                new AudioEndpoint("stale", "Old Name", 2, false, containerId),
                new AudioEndpoint("unplugged", "Old Name", 8, false, containerId),
                new AudioEndpoint("active", "Old Name", 1, true, containerId)
            ]),
            new FakePairedDeviceSource([
                new("paired", "New Name", BluetoothDeviceKind.Audio, false, containerId)
            ]));

        var device = Assert.Single(await catalog.GetDevicesAsync());

        Assert.Equal("New Name", device.Name);
        Assert.Equal(["active", "unplugged"], device.EndpointIds);
        Assert.True(device.IsConnected);
        Assert.True(device.CanSelect);
        Assert.True(device.CanDisconnect);
    }

    [Fact]
    public async Task MissingConnectionMetadataDoesNotPretendDeviceIsDisconnected()
    {
        var catalog = new BluetoothDeviceCatalog(
            new FakeEndpointSource([]),
            new FakePairedDeviceSource([
                new("unknown", "Unclassified device", BluetoothDeviceKind.Other)
            ]));

        var device = Assert.Single(await catalog.GetDevicesAsync());

        Assert.Null(device.IsConnected);
        Assert.Equal("Paired - status unknown", device.ConnectionStatus);
        Assert.False(device.CanSelect);
    }

    [Theory]
    [InlineData(2u)]
    [InlineData(4u)]
    public async Task DisabledOrAbsentAudioEndpointDoesNotEnableControls(uint state)
    {
        var catalog = new BluetoothDeviceCatalog(
            new FakeEndpointSource([new AudioEndpoint("endpoint", "Studio Pair", state, false)]),
            new FakePairedDeviceSource([Device("Studio Pair", "01")]));

        var device = Assert.Single(await catalog.GetDevicesAsync());

        Assert.False(device.IsAvailable);
        Assert.False(device.CanSelect);
        Assert.False(device.CanDisconnect);
    }

    [Fact]
    public async Task SameNamedWiredOutputCannotEnableMouseOrBluetoothAudioControls()
    {
        var catalog = new BluetoothDeviceCatalog(
            new FakeEndpointSource([
                new AudioEndpoint("mouse-name", "Mouse", 1, false),
                new AudioEndpoint("wired", "Headphones (Studio Pair)", 1, true, Guid.NewGuid())
            ]),
            new FakePairedDeviceSource([
                new("mouse", "Mouse", BluetoothDeviceKind.Mouse, true),
                new("audio", "Studio Pair", BluetoothDeviceKind.Audio, true, Guid.NewGuid())
            ]));

        Assert.All(await catalog.GetDevicesAsync(), device =>
        {
            Assert.Empty(device.EndpointIds);
            Assert.False(device.CanSelect);
            Assert.False(device.CanDisconnect);
        });
    }

    private static PairedBluetoothDevice Device(string name, string address) =>
        new(address, name, BluetoothDeviceKind.Audio, false);

    private sealed class FakeEndpointSource(IReadOnlyList<AudioEndpoint> endpoints)
        : IAudioEndpointSource
    {
        public IReadOnlyList<AudioEndpoint> GetRenderEndpoints() => endpoints;
    }

    private sealed class FakePairedDeviceSource(IReadOnlyList<PairedBluetoothDevice> devices)
        : IPairedBluetoothDeviceSource
    {
        public Task<IReadOnlyList<PairedBluetoothDevice>> GetPairedDevicesAsync() =>
            Task.FromResult(devices);
    }
}
