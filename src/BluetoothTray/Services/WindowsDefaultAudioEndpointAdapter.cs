using System.Runtime.InteropServices;

namespace BluetoothTray.Services;

public static class WindowsDefaultAudioEndpointAdapter
{
    public static void SetDefault(string endpointId)
    {
        var type = Type.GetTypeFromCLSID(
            new Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9"),
            throwOnError: true)!;
        var policy = (IPolicyConfig)Activator.CreateInstance(type)!;
        try
        {
            Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(endpointId, AudioRole.Console));
            Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(endpointId, AudioRole.Multimedia));
        }
        finally
        {
            Marshal.ReleaseComObject(policy);
        }
    }

    private enum AudioRole
    {
        Console = 0,
        Multimedia = 1,
        Communications = 2
    }

    [ComImport]
    [Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat(IntPtr deviceId, out IntPtr format);
        [PreserveSig] int GetDeviceFormat(IntPtr deviceId, int defaultFormat, out IntPtr format);
        [PreserveSig] int ResetDeviceFormat(IntPtr deviceId);
        [PreserveSig] int SetDeviceFormat(IntPtr deviceId, IntPtr format, IntPtr mixFormat);
        [PreserveSig] int GetProcessingPeriod(IntPtr deviceId, IntPtr defaultPeriod, out IntPtr period);
        [PreserveSig] int SetProcessingPeriod(IntPtr deviceId, IntPtr period);
        [PreserveSig] int GetShareMode(IntPtr deviceId, IntPtr mode);
        [PreserveSig] int SetShareMode(IntPtr deviceId, IntPtr mode);
        [PreserveSig] int GetPropertyValue(IntPtr deviceId, IntPtr key, IntPtr value);
        [PreserveSig] int SetPropertyValue(IntPtr deviceId, IntPtr key, IntPtr value);
        [PreserveSig] int SetDefaultEndpoint(
            [MarshalAs(UnmanagedType.LPWStr)] string deviceId,
            AudioRole role);
        [PreserveSig] int SetEndpointVisibility(IntPtr deviceId, int visible);
    }
}
