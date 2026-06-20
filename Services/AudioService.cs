using System.Runtime.InteropServices;
using Win10BottomMenu.Models;

namespace Win10BottomMenu.Services;

public sealed partial class AudioService : IAudioService
{
    private static readonly Guid EndpointVolumeIid = typeof(IAudioEndpointVolume).GUID;
    private static readonly Guid PolicyConfigClassId = new("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9");

    public AudioState GetState()
    {
        var enumerator = CreateEnumerator();
        IMMDevice? defaultDevice = null;
        IMMDeviceCollection? collection = null;
        object? endpointObject = null;

        try
        {
            Marshal.ThrowExceptionForHR(enumerator.GetDefaultAudioEndpoint(
                EDataFlow.Render, ERole.Multimedia, out defaultDevice));
            Marshal.ThrowExceptionForHR(defaultDevice.GetId(out var defaultDeviceId));
            var defaultDeviceName = GetFriendlyName(defaultDevice);

            var endpointVolumeIid = EndpointVolumeIid;
            Marshal.ThrowExceptionForHR(defaultDevice.Activate(
                ref endpointVolumeIid, ClsCtx.All, IntPtr.Zero, out endpointObject));
            if (endpointObject is not IAudioEndpointVolume endpointVolume)
            {
                throw new InvalidOperationException("Windows hat keine Endpoint-Volume-Schnittstelle bereitgestellt.");
            }

            Marshal.ThrowExceptionForHR(endpointVolume.GetMasterVolumeLevelScalar(out var masterVolume));
            Marshal.ThrowExceptionForHR(endpointVolume.GetMute(out var isMuted));

            Marshal.ThrowExceptionForHR(enumerator.EnumAudioEndpoints(
                EDataFlow.Render, DeviceState.Active, out collection));
            var devices = ReadDevices(collection, defaultDeviceId);

            return new AudioState(defaultDeviceName, masterVolume, isMuted, devices);
        }
        finally
        {
            Release(endpointObject);
            Release(collection);
            Release(defaultDevice);
            Release(enumerator);
        }
    }

    public void SetMasterVolume(float volume) => WithEndpoint(endpoint =>
    {
        Marshal.ThrowExceptionForHR(endpoint.SetMasterVolumeLevelScalar(Math.Clamp(volume, 0f, 1f), Guid.Empty));
        return 0;
    });

    public void SetMuted(bool muted) => WithEndpoint(volume =>
    {
        Marshal.ThrowExceptionForHR(volume.SetMute(muted, Guid.Empty));
        return 0;
    });

    private static List<AudioDeviceInfo> ReadDevices(
        IMMDeviceCollection collection,
        string defaultDeviceId)
    {
        var result = new List<AudioDeviceInfo>();
        Marshal.ThrowExceptionForHR(collection.GetCount(out var count));
        for (var index = 0; index < count; index++)
        {
            IMMDevice? device = null;
            try
            {
                Marshal.ThrowExceptionForHR(collection.Item(index, out device));
                Marshal.ThrowExceptionForHR(device.GetId(out var id));
                result.Add(new AudioDeviceInfo(
                    id,
                    GetFriendlyName(device),
                    StringComparer.Ordinal.Equals(id, defaultDeviceId)));
            }
            finally
            {
                Release(device);
            }
        }

        return result;
    }

    public bool TrySetDefaultDevice(string deviceId, out string? errorMessage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        object? policyObject = null;
        try
        {
            // IPolicyConfig ist nicht offiziell dokumentiert. Der Aufruf ist isoliert und
            // fällt auf eine verständliche Fehlermeldung zurück, falls Windows ihn ändert.
            var type = Type.GetTypeFromCLSID(PolicyConfigClassId, true)!;
            policyObject = Activator.CreateInstance(type);
            var policy = (IPolicyConfig)policyObject!;

            foreach (var role in new[] { ERole.Console, ERole.Multimedia, ERole.Communications })
            {
                Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(deviceId, role));
            }

            errorMessage = null;
            return true;
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or UnauthorizedAccessException)
        {
            errorMessage = ex.Message;
            return false;
        }
        finally
        {
            Release(policyObject);
        }
    }

    private static T WithEndpoint<T>(Func<IAudioEndpointVolume, T> operation)
    {
        var enumerator = CreateEnumerator();
        IMMDevice? device = null;
        object? endpointObject = null;
        try
        {
            Marshal.ThrowExceptionForHR(enumerator.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out device));
            var endpointVolumeIid = EndpointVolumeIid;
            Marshal.ThrowExceptionForHR(device.Activate(ref endpointVolumeIid, ClsCtx.All, IntPtr.Zero, out endpointObject));
            if (endpointObject is not IAudioEndpointVolume endpointVolume)
            {
                throw new InvalidOperationException("Windows hat keine Endpoint-Volume-Schnittstelle bereitgestellt.");
            }
            return operation(endpointVolume);
        }
        finally
        {
            Release(endpointObject);
            Release(device);
            Release(enumerator);
        }
    }

    private static IMMDeviceEnumerator CreateEnumerator() =>
        (IMMDeviceEnumerator)(object)new MMDeviceEnumeratorComObject();

    private static string GetFriendlyName(IMMDevice device)
    {
        IPropertyStore? store = null;
        PropVariant value = default;
        try
        {
            Marshal.ThrowExceptionForHR(device.OpenPropertyStore(StorageAccessMode.Read, out store));
            var key = PropertyKey.DeviceFriendlyName;
            Marshal.ThrowExceptionForHR(store.GetValue(ref key, out value));
            return value.GetString() ?? "Unbekanntes Audiogerät";
        }
        finally
        {
            value.Clear();
            Release(store);
        }
    }

    private static void Release(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
        {
            Marshal.FinalReleaseComObject(value);
        }
    }

    private enum EDataFlow { Render, Capture, All }
    private enum ERole { Console, Multimedia, Communications }

    [Flags]
    private enum DeviceState : uint { Active = 1 }

    [Flags]
    private enum ClsCtx : uint
    {
        InprocServer = 0x1, InprocHandler = 0x2, LocalServer = 0x4,
        RemoteServer = 0x10, All = InprocServer | InprocHandler | LocalServer | RemoteServer
    }

    private enum StorageAccessMode : uint { Read = 0 }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private sealed class MMDeviceEnumeratorComObject { }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(EDataFlow dataFlow, DeviceState stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
    private interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int Item(int index, out IMMDevice device);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    private interface IMMDevice
    {
        [PreserveSig]
        int Activate(ref Guid iid, ClsCtx clsCtx, IntPtr activationParams,
            [MarshalAs(UnmanagedType.IUnknown)] out object instance);
        [PreserveSig] int OpenPropertyStore(StorageAccessMode access, out IPropertyStore properties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out DeviceState state);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
        [PreserveSig] int SetValue(ref PropertyKey key, ref PropVariant value);
        [PreserveSig] int Commit();
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    private interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float levelDb, Guid eventContext);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, Guid eventContext);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float levelDb, Guid eventContext);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, Guid eventContext);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float levelDb);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, Guid eventContext);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        [PreserveSig] int GetVolumeStepInfo(out uint step, out uint stepCount);
        [PreserveSig] int VolumeStepUp(Guid eventContext);
        [PreserveSig] int VolumeStepDown(Guid eventContext);
        [PreserveSig] int QueryHardwareSupport(out uint mask);
        [PreserveSig] int GetVolumeRange(out float minDb, out float maxDb, out float incrementDb);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr format);
        [PreserveSig] int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int defaultFormat, IntPtr format);
        [PreserveSig] int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId);
        [PreserveSig] int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr endpointFormat, IntPtr mixFormat);
        [PreserveSig] int GetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int defaultPeriod, IntPtr period, IntPtr minimumPeriod);
        [PreserveSig] int SetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr period);
        [PreserveSig] int GetShareMode([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr mode);
        [PreserveSig] int SetShareMode([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr mode);
        [PreserveSig] int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr key, IntPtr value);
        [PreserveSig] int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr key, IntPtr value);
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, ERole role);
        [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int visible);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey
    {
        public Guid FormatId;
        public uint PropertyId;

        public static PropertyKey DeviceFriendlyName => new()
        {
            FormatId = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),
            PropertyId = 14
        };
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct PropVariant
    {
        [FieldOffset(0)] private readonly ushort type;
        [FieldOffset(8)] private readonly IntPtr pointerValue;

        public readonly string? GetString() => type == 31 ? Marshal.PtrToStringUni(pointerValue) : null;

        public void Clear()
        {
            if (type != 0)
            {
                _ = PropVariantClear(ref this);
            }
        }
    }

    [LibraryImport("ole32.dll")]
    private static partial int PropVariantClear(ref PropVariant value);
}
