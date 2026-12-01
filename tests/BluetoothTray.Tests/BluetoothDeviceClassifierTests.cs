using BluetoothTray.Models;
using BluetoothTray.Services;

namespace BluetoothTray.Tests;

public sealed class BluetoothDeviceClassifierTests
{
    [Fact]
    public void RecognizesLeMouseAndHeadsetCategoriesWithoutClassicClass()
    {
        Assert.Equal(BluetoothDeviceKind.Mouse,
            BluetoothDeviceClassifier.GetKind(["Input.Mouse"]));
        Assert.Equal(BluetoothDeviceKind.Audio,
            BluetoothDeviceClassifier.GetKind(["Communication.Headset.Bluetooth"]));
    }

    [Theory]
    [InlineData(1, BluetoothDeviceKind.Keyboard)]
    [InlineData(2, BluetoothDeviceKind.Mouse)]
    [InlineData(4, BluetoothDeviceKind.GameController)]
    public void RecognizesLeHidAppearanceWithoutCategories(int subcategory, BluetoothDeviceKind expected)
    {
        Assert.Equal(expected, BluetoothDeviceClassifier.GetKind(
            [], appearanceCategory: 15, appearanceSubcategory: (ushort)subcategory));
    }

    [Theory]
    [InlineData(4, 1, BluetoothDeviceKind.Audio)]
    [InlineData(5, 0x10, BluetoothDeviceKind.Keyboard)]
    [InlineData(5, 0x20, BluetoothDeviceKind.Mouse)]
    [InlineData(5, 0x30, BluetoothDeviceKind.KeyboardAndMouse)]
    public void RecognizesClassicDeviceClass(int major, int minor, BluetoothDeviceKind expected)
    {
        Assert.Equal(expected,
            BluetoothDeviceClassifier.GetKind([], (ushort)major, (ushort)minor));
    }

    [Fact]
    public void MissingMetadataRemainsUnclassified()
    {
        Assert.Equal(BluetoothDeviceKind.Other, BluetoothDeviceClassifier.GetKind([]));
    }
}
