using BluetoothTray.Models;
using BluetoothTray.Services;

namespace BluetoothTray.Tests;

public sealed class BluetoothDeviceMatcherTests
{
    [Fact]
    public void MatchesEndpointNameToPairedNameAfterRemovingWindowsProfileText()
    {
        var paired = Device("Studio Pair", BluetoothDeviceKind.Audio);

        var match = BluetoothDeviceMatcher.FindPairedDevice(
            "Headphones (Studio Pair Stereo)",
            [paired]);

        Assert.Equal(paired, match);
    }

    [Fact]
    public void PrefersLongestPairedNameAndIgnoresNonAudioDevices()
    {
        var generic = Device("Sound", BluetoothDeviceKind.Audio);
        var specific = Device("Sound Bar", BluetoothDeviceKind.Audio);
        var keyboard = Device("Sound Bar", BluetoothDeviceKind.Keyboard);

        var match = BluetoothDeviceMatcher.FindPairedDevice(
            "Speakers (Sound Bar Stereo)",
            [generic, specific, keyboard]);

        Assert.Equal(specific, match);
    }

    [Fact]
    public void DoesNotGuessBetweenIdenticallyNamedAudioDevices()
    {
        Assert.Null(BluetoothDeviceMatcher.FindPairedDevice("Headphones (Studio Pair)", [
            Device("Studio Pair", BluetoothDeviceKind.Audio),
            Device("Studio Pair", BluetoothDeviceKind.Audio)
        ]));
    }

    private static PairedBluetoothDevice Device(string name, BluetoothDeviceKind kind) =>
        new(Guid.NewGuid().ToString("N"), name, kind);
}
