using System.ComponentModel;
using System.Runtime.InteropServices;
using BluetoothTray.Models;

namespace BluetoothTray.Services;

public sealed class WindowsBluetoothDeviceSource : IPairedBluetoothDeviceSource
{
    public IReadOnlyList<PairedBluetoothDevice> GetPairedDevices()
    {
        var search = new BluetoothDeviceSearchParameters
        {
            Size = (uint)Marshal.SizeOf<BluetoothDeviceSearchParameters>(),
            ReturnAuthenticated = true,
            ReturnRemembered = true,
            ReturnConnected = true
        };
        var info = BluetoothDeviceInfo.Create();
        var handle = NativeMethods.BluetoothFindFirstDevice(ref search, ref info);
        if (handle == IntPtr.Zero)
        {
            var error = Marshal.GetLastWin32Error();
            if (error is 0 or 259 or 1168)
            {
                return [];
            }

            throw new Win32Exception(error, "Windows could not enumerate paired Bluetooth devices.");
        }

        try
        {
            var devices = new List<PairedBluetoothDevice>();
            while (true)
            {
                if (info.Authenticated || info.Remembered)
                {
                    devices.Add(new PairedBluetoothDevice(
                        info.Address.ToString("X12"),
                        info.Name.TrimEnd('\0'),
                        info.ClassOfDevice));
                }

                info = BluetoothDeviceInfo.Create();
                if (NativeMethods.BluetoothFindNextDevice(handle, ref info))
                {
                    continue;
                }

                var error = Marshal.GetLastWin32Error();
                if (error is not 0 and not 259)
                {
                    throw new Win32Exception(error, "Windows stopped enumerating paired Bluetooth devices.");
                }

                break;
            }

            return devices;
        }
        finally
        {
            NativeMethods.BluetoothFindDeviceClose(handle);
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct BluetoothDeviceSearchParameters
    {
        public uint Size;
        [MarshalAs(UnmanagedType.Bool)] public bool ReturnAuthenticated;
        [MarshalAs(UnmanagedType.Bool)] public bool ReturnRemembered;
        [MarshalAs(UnmanagedType.Bool)] public bool ReturnUnknown;
        [MarshalAs(UnmanagedType.Bool)] public bool ReturnConnected;
        [MarshalAs(UnmanagedType.Bool)] public bool IssueInquiry;
        public byte TimeoutMultiplier;
        public IntPtr Radio;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct BluetoothDeviceInfo
    {
        public uint Size;
        public ulong Address;
        public uint ClassOfDevice;
        [MarshalAs(UnmanagedType.Bool)] public bool Connected;
        [MarshalAs(UnmanagedType.Bool)] public bool Remembered;
        [MarshalAs(UnmanagedType.Bool)] public bool Authenticated;
        private NativeSystemTime LastSeen;
        private NativeSystemTime LastUsed;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)] public string Name;

        public static BluetoothDeviceInfo Create() => new()
        {
            Size = (uint)Marshal.SizeOf<BluetoothDeviceInfo>(),
            Name = string.Empty
        };
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeSystemTime
    {
        public ushort Year;
        public ushort Month;
        public ushort DayOfWeek;
        public ushort Day;
        public ushort Hour;
        public ushort Minute;
        public ushort Second;
        public ushort Milliseconds;
    }

    private static class NativeMethods
    {
        [DllImport("bthprops.cpl", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr BluetoothFindFirstDevice(
            ref BluetoothDeviceSearchParameters searchParameters,
            ref BluetoothDeviceInfo deviceInfo);

        [DllImport("bthprops.cpl", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool BluetoothFindNextDevice(
            IntPtr deviceFind,
            ref BluetoothDeviceInfo deviceInfo);

        [DllImport("bthprops.cpl", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool BluetoothFindDeviceClose(IntPtr deviceFind);
    }
}
