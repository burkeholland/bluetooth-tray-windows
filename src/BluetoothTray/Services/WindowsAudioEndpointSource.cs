using System.Runtime.InteropServices;
using BluetoothTray.Models;

namespace BluetoothTray.Services;

public sealed class WindowsAudioEndpointSource : IAudioEndpointSource, IBluetoothAudioController
{
    internal const uint DeviceStateActive = 0x1;
    internal const uint DeviceStateNotPresent = 0x4;
    internal const uint DeviceStateUnplugged = 0x8;
    private const uint DeviceStateAll = 0xF;
    private const int ClsctxAll = 0x17;

    public IReadOnlyList<AudioEndpoint> GetRenderEndpoints()
    {
        var enumerator = CreateEnumerator();
        IMMDeviceCollection? collection = null;
        IMMDevice? defaultDevice = null;
        try
        {
            var defaultId = TryGetDefaultEndpointId(enumerator, out defaultDevice);
            Marshal.ThrowExceptionForHR(enumerator.EnumAudioEndpoints(
                DataFlow.Render, DeviceStateAll, out collection));
            Marshal.ThrowExceptionForHR(collection.GetCount(out var count));

            var endpoints = new List<AudioEndpoint>((int)count);
            for (uint index = 0; index < count; index++)
            {
                IMMDevice? device = null;
                try
                {
                    Marshal.ThrowExceptionForHR(collection.Item(index, out device));
                    Marshal.ThrowExceptionForHR(device.GetId(out var idPointer));
                    string id;
                    try
                    {
                        id = Marshal.PtrToStringUni(idPointer) ?? string.Empty;
                    }
                    finally
                    {
                        Marshal.FreeCoTaskMem(idPointer);
                    }
                    Marshal.ThrowExceptionForHR(device.GetState(out var state));
                    string? name;
                    try
                    {
                        name = GetFriendlyName(device);
                    }
                    catch (COMException)
                    {
                        name = null;
                    }

                    endpoints.Add(new AudioEndpoint(
                        id,
                        name ?? id,
                        state,
                        string.Equals(id, defaultId, StringComparison.OrdinalIgnoreCase),
                        GetContainerId(device)));
                }
                finally
                {
                    Release(device);
                }
            }

            return endpoints;
        }
        finally
        {
            Release(defaultDevice);
            Release(collection);
            Release(enumerator);
        }
    }

    public void RequestConnection(string endpointId, bool connect)
    {
        IKsControl? control = null;
        try
        {
            control = GetKsControl(endpointId);
            var property = new KsProperty
            {
                Set = BluetoothAudioPropertySet,
                Id = connect ? 0u : 1u,
                Flags = 0x2
            };
            Marshal.ThrowExceptionForHR(control.KsProperty(
                ref property, (uint)Marshal.SizeOf<KsProperty>(),
                IntPtr.Zero, 0, out _));

            if (connect)
            {
                var timeout = DateTime.UtcNow.AddSeconds(8);
                while (DateTime.UtcNow < timeout)
                {
                    if (GetRenderEndpoints().Any(endpoint =>
                        string.Equals(endpoint.Id, endpointId, StringComparison.OrdinalIgnoreCase) &&
                        endpoint.State == DeviceStateActive))
                    {
                        return;
                    }

                    Thread.Sleep(500);
                }

                throw new TimeoutException(
                    "Windows accepted the connection request, but the audio endpoint did not become active.");
            }
        }
        finally
        {
            Release(control);
        }
    }

    public void SetDefaultOutput(string endpointId) =>
        WindowsDefaultAudioEndpointAdapter.SetDefault(endpointId);

    private static IMMDeviceEnumerator CreateEnumerator()
    {
        var type = Type.GetTypeFromCLSID(AudioEnumeratorClassId, throwOnError: true)!;
        return (IMMDeviceEnumerator)Activator.CreateInstance(type)!;
    }

    private static IMMDevice GetDevice(string endpointId)
    {
        var enumerator = CreateEnumerator();
        try
        {
            Marshal.ThrowExceptionForHR(enumerator.GetDevice(endpointId, out var device));
            return device;
        }
        finally
        {
            Release(enumerator);
        }
    }

    private static IKsControl GetKsControl(string endpointId)
    {
        var endpoint = GetDevice(endpointId);
        IDeviceTopology? topology = null;
        IMMDevice? adapter = null;
        try
        {
            var topologyIid = DeviceTopologyInterfaceId;
            Marshal.ThrowExceptionForHR(endpoint.Activate(
                ref topologyIid, ClsctxAll, IntPtr.Zero, out var topologyObject));
            topology = (IDeviceTopology)topologyObject;

            Marshal.ThrowExceptionForHR(topology.GetDeviceId(out var adapterIdPointer));
            string adapterId;
            try
            {
                adapterId = Marshal.PtrToStringUni(adapterIdPointer)
                    ?? throw new InvalidOperationException("The audio adapter ID is unavailable.");
            }
            finally
            {
                Marshal.FreeCoTaskMem(adapterIdPointer);
            }

            var enumerator = CreateEnumerator();
            try
            {
                Marshal.ThrowExceptionForHR(enumerator.GetDevice(adapterId, out adapter));
            }
            finally
            {
                Release(enumerator);
            }

            var controlIid = KsControlInterfaceId;
            Marshal.ThrowExceptionForHR(adapter.Activate(
                ref controlIid, ClsctxAll, IntPtr.Zero, out var controlObject));
            return (IKsControl)controlObject;
        }
        finally
        {
            Release(adapter);
            Release(topology);
            Release(endpoint);
        }
    }

    private static string? TryGetDefaultEndpointId(
        IMMDeviceEnumerator enumerator,
        out IMMDevice? defaultDevice)
    {
        defaultDevice = null;
        var result = enumerator.GetDefaultAudioEndpoint(
            DataFlow.Render, AudioRole.Multimedia, out defaultDevice);
        if (result < 0 || defaultDevice is null)
        {
            return null;
        }

        Marshal.ThrowExceptionForHR(defaultDevice.GetId(out var idPointer));
        try
        {
            return Marshal.PtrToStringUni(idPointer);
        }
        finally
        {
            Marshal.FreeCoTaskMem(idPointer);
        }
    }

    private static string? GetFriendlyName(IMMDevice device)
    {
        Marshal.ThrowExceptionForHR(device.OpenPropertyStore(0, out var store));
        try
        {
            var key = new PropertyKey
            {
                FormatId = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),
                PropertyId = 14
            };
            Marshal.ThrowExceptionForHR(store.GetValue(ref key, out var value));
            try
            {
                return value.Type == 31
                    ? Marshal.PtrToStringUni(value.StringPointer)
                    : null;
            }
            finally
            {
                NativeMethods.PropVariantClear(ref value);
            }
        }
        finally
        {
            Release(store);
        }
    }

    private static Guid? GetContainerId(IMMDevice device)
    {
        Marshal.ThrowExceptionForHR(device.OpenPropertyStore(0, out var store));
        try
        {
            var key = new PropertyKey
            {
                FormatId = new Guid("8C7ED206-3F8A-4827-B3AB-AE9E1FAEFC6C"),
                PropertyId = 2
            };
            Marshal.ThrowExceptionForHR(store.GetValue(ref key, out var value));
            try
            {
                return value.Type == 72 && value.StringPointer != IntPtr.Zero
                    ? Marshal.PtrToStructure<Guid>(value.StringPointer) : null;
            }
            finally
            {
                NativeMethods.PropVariantClear(ref value);
            }
        }
        finally
        {
            Release(store);
        }
    }

    private static void Release(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
        {
            Marshal.ReleaseComObject(value);
        }
    }

    private static readonly Guid AudioEnumeratorClassId =
        new("BCDE0395-E52F-467C-8E3D-C4579291692E");
    private static readonly Guid KsControlInterfaceId =
        new("28F54685-06FD-11D2-B27A-00A0C9223196");
    private static readonly Guid DeviceTopologyInterfaceId =
        new("2A07407E-6497-4A18-9787-32F79BD0D98F");
    private static readonly Guid BluetoothAudioPropertySet =
        new("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D");

    private enum DataFlow
    {
        Render = 0
    }

    private enum AudioRole
    {
        Multimedia = 1
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey
    {
        public Guid FormatId;
        public uint PropertyId;
    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct PropVariant
    {
        [FieldOffset(0)] public ushort Type;
        [FieldOffset(8)] public IntPtr StringPointer;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KsProperty
    {
        public Guid Set;
        public uint Id;
        public uint Flags;
    }

    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(DataFlow dataFlow, uint stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(DataFlow dataFlow, AudioRole role, out IMMDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport]
    [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int Item(uint index, out IMMDevice device);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int classContext, IntPtr activationParameters, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
        [PreserveSig] int OpenPropertyStore(uint access, out IPropertyStore properties);
        [PreserveSig] int GetId(out IntPtr id);
        [PreserveSig] int GetState(out uint state);
    }

    [ComImport]
    [Guid("2A07407E-6497-4A18-9787-32F79BD0D98F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDeviceTopology
    {
        [PreserveSig] int GetConnectorCount(out uint count);
        [PreserveSig] int GetConnector(uint index, out IntPtr connector);
        [PreserveSig] int GetSubunitCount(out uint count);
        [PreserveSig] int GetSubunit(uint index, out IntPtr subunit);
        [PreserveSig] int GetPartById(uint partId, out IntPtr part);
        [PreserveSig] int GetDeviceId(out IntPtr deviceId);
    }

    [ComImport]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
        [PreserveSig] int SetValue(ref PropertyKey key, ref PropVariant value);
        [PreserveSig] int Commit();
    }

    [ComImport]
    [Guid("28F54685-06FD-11D2-B27A-00A0C9223196")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IKsControl
    {
        [PreserveSig] int KsProperty(
            ref KsProperty property,
            uint propertyLength,
            IntPtr propertyData,
            uint dataLength,
            out uint bytesReturned);
        [PreserveSig] int KsMethod(IntPtr method, uint methodLength, IntPtr methodData, uint dataLength, out uint bytesReturned);
        [PreserveSig] int KsEvent(IntPtr eventData, uint eventLength, IntPtr data, uint dataLength, out uint bytesReturned);
    }

    private static class NativeMethods
    {
        [DllImport("ole32.dll")]
        public static extern int PropVariantClear(ref PropVariant variant);
    }
}
