using BluetoothTray.Models;
using BluetoothTray.Services;

namespace BluetoothTray.Tests;

public sealed class BluetoothDeviceMatcherTests
{
    [Fact]
    public void IsAudioDevice_UsesBluetoothMajorClass()
    {
        Assert.True(BluetoothDeviceMatcher.IsAudioDevice(Device("Headphones", 0x0404)));
        Assert.False(BluetoothDeviceMatcher.IsAudioDevice(Device("Keyboard", 0x0500)));
    }

    [Fact]
    public void MatchesEndpointNameToPairedNameAfterRemovingWindowsProfileText()
    {
        var paired = Device("Studio Pair", 0x0404);

        var match = BluetoothDeviceMatcher.FindPairedDevice(
            "Headphones (Studio Pair Stereo)",
            [paired]);

        Assert.Equal(paired, match);
    }

    [Fact]
    public void PrefersLongestPairedNameAndIgnoresNonAudioDevices()
    {
        var generic = Device("Sound", 0x0400);
        var specific = Device("Sound Bar", 0x0400);
        var keyboard = Device("Sound Bar", 0x0500);

        var match = BluetoothDeviceMatcher.FindPairedDevice(
            "Speakers (Sound Bar Stereo)",
            [generic, specific, keyboard]);

        Assert.Equal(specific, match);
    }

    [Fact]
    public void RecognizesBluetoothEndpointIdWithoutNameMatch()
    {
        Assert.True(BluetoothDeviceMatcher.IsBluetoothEndpoint(
            @"BTHENUM\DEV_001122334455",
            "Headphones",
            []));
        Assert.False(BluetoothDeviceMatcher.IsBluetoothEndpoint(
            @"USB\VID_1234",
            "Headphones",
            []));
    }

    private static PairedBluetoothDevice Device(string name, uint classOfDevice) =>
        new(Guid.NewGuid().ToString("N"), name, classOfDevice);
}
