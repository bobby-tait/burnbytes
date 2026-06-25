using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Burnbytes;

public static class CleanupApi
{
    public const string VolumeCacheStoreKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches\";

    public static CleanupHandler InitializeHandler(string VolumeCacheName, string TargetDriveLetter)
    {
        var evcProps = new CleanupHandler() { DefaultName = VolumeCacheName };
        using (var rKey = Registry.LocalMachine.OpenSubKey(VolumeCacheStoreKey + VolumeCacheName, false))
        {
            // StateFlags specify if a particular handler was used last time Disk Cleanup ran as Administrator
            evcProps.StateFlag = (int)rKey.GetValue("StateFlags", 0) == 0 ? false : true;
            evcProps.HandlerGuid = new Guid((string)rKey.GetValue(null));
            object evcInstance;
            // This is needed due to Data Driven Cleaner {C0E13E61-0CC6-11d1-BBB6-0060978B2AE6} always throwing E_NOTIMPLEMENTED on <= Windows 7
            try { evcInstance = Activator.CreateInstance(Type.GetTypeFromCLSID(evcProps.HandlerGuid)); }
            catch
            {
                //System.Windows.Forms.MessageBox.Show(evcProps.HandlerGuid.ToString(), "Failed to load provider");
                return null;
            }
            // Check if newer interface with InitializeEx is available
            if (evcInstance is IEmptyVolumeCache2 ex2Instance)
            {
                int initRes = ex2Instance.InitializeEx(rKey.Handle.DangerousGetHandle(), TargetDriveLetter, VolumeCacheName, out IntPtr ppwszDisplayName, out IntPtr ppwszDescription, out IntPtr ppwszBtnText, out uint pdwFlags);
                // Discard handler if initialization failed
                if (initRes != 0)
                {
                    try { ex2Instance.Deactivate(out uint dummy); } catch { }
                    Marshal.FinalReleaseComObject(ex2Instance);
                    return null;
                }
                evcProps.DisplayName = Marshal.PtrToStringAuto(ppwszDisplayName);
                evcProps.Description = Marshal.PtrToStringAuto(ppwszDescription);
                evcProps.ButtonText = Marshal.PtrToStringAuto(ppwszBtnText);
                evcProps.Flags = (HandlerFlags)pdwFlags;
                evcProps.Instance = ex2Instance;
            }
            else
            {
                // It appears that only the old interface is available
                IEmptyVolumeCache vcInstance = (IEmptyVolumeCache)evcInstance;
                int initRes = vcInstance.Initialize(rKey.Handle.DangerousGetHandle(), TargetDriveLetter, out IntPtr ppwszDisplayName, out IntPtr ppwszDescription, out uint pdwFlags);
                // Discard handler if initialization failed
                if (initRes != 0)
                {
                    try { vcInstance.Deactivate(out uint dummy); } catch { }
                    Marshal.FinalReleaseComObject(vcInstance);
                    return null;
                }
                evcProps.DisplayName = Marshal.PtrToStringAuto(ppwszDisplayName);
                evcProps.Description = Marshal.PtrToStringAuto(ppwszDescription);
                evcProps.Flags = (HandlerFlags)pdwFlags;
                evcProps.Instance = vcInstance;
            }
            evcProps.IconHint = rKey.GetValue("IconPath", null);
            if (evcProps.IconHint is null)
            {
                // Icons can sometimes be provided by the DefaultIcon of a handler's class
                RegistryKey hkrKey = Registry.ClassesRoot.OpenSubKey(string.Format("CLSID\\{{{0}}}\\DefaultIcon", evcProps.HandlerGuid));
                if (hkrKey is not null)
                {
                    evcProps.IconHint = (string)hkrKey.GetValue(null);
                    hkrKey.Close();
                }
            }
            evcProps.PreProcHint = (string)rKey.GetValue("PreCleanupString", null);
            evcProps.PostProcHint = (string)rKey.GetValue("CleanupString", null);
            #region Multi-Type registry value to uint loader
            object optValObj = rKey.GetValue("Flags");
            if (optValObj is not null)
            {
                RegistryValueKind optValKind = rKey.GetValueKind("Flags");
                uint optVal = 0;
                switch (optValKind)
                {
                    case RegistryValueKind.Binary:
                        optVal = BitConverter.ToUInt32((byte[])optValObj, 0);
                        break;
                    case RegistryValueKind.DWord:
                        optVal = (uint)(int)optValObj;
                        break;
                }
                if (optVal > 0)
                    evcProps.DataDrivenFlags = (DDCFlags)optVal;
            }
            optValObj = rKey.GetValue("Priority");
            if (optValObj is not null)
            {
                RegistryValueKind optValKind = rKey.GetValueKind("Priority");
                uint optVal = 0;
                switch (optValKind)
                {
                    case RegistryValueKind.Binary:
                        optVal = BitConverter.ToUInt32((byte[])optValObj, 0);
                        break;
                    case RegistryValueKind.DWord:
                        optVal = (uint)(int)optValObj;
                        break;
                }
                if (optVal > 0)
                    evcProps.Priority = optVal;
            }
            #endregion
            // Multiple paths strike again, we check if there's a Property Bag or PE resource contain strings in case we still have none loaded
            if (evcProps.DisplayName is null)
            {
                string optionalValue = (string)rKey.GetValue("PropertyBag", null);
                if (optionalValue is not null)
                {
                    IPropertyBag pbInstance = (IPropertyBag)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(optionalValue)));
                    object bagContent = "";
                    if (pbInstance.Read("display", ref bagContent, IntPtr.Zero) == 0)
                        evcProps.DisplayName = (string)bagContent;
                    if (pbInstance.Read("Description", ref bagContent, IntPtr.Zero) == 0)
                        evcProps.Description = (string)bagContent;
                    if (pbInstance.Read("AdvancedButtonText", ref bagContent, IntPtr.Zero) == 0)
                        evcProps.ButtonText = (string)bagContent;
                    Marshal.FinalReleaseComObject(pbInstance);
                    return evcProps;
                }
                optionalValue = (string)rKey.GetValue("display", null);
                if (optionalValue is not null)
                {
                    StringBuilder strBld = new(513);
                    NativeMethods.SHLoadIndirectString(optionalValue, strBld, 513, IntPtr.Zero);
                    evcProps.DisplayName = strBld.ToString();
                    optionalValue = (string)rKey.GetValue("Description", null);
                    strBld.Clear();
                    NativeMethods.SHLoadIndirectString(optionalValue, strBld, 513, IntPtr.Zero);
                    evcProps.Description = strBld.ToString();
                    optionalValue = (string)rKey.GetValue("AdvancedButtonText", null);
                    strBld.Clear();
                    NativeMethods.SHLoadIndirectString(optionalValue, strBld, 513, IntPtr.Zero);
                    evcProps.ButtonText = strBld.ToString();
                    return evcProps;
                }
            }
        }
        if (evcProps.DisplayName is null)
            evcProps.DisplayName = VolumeCacheName;
        return evcProps;
    }

    public static void ReinstateHandlers(List<CleanupHandler> cleanupHandlers, string targetDriveLetter)
    {
        foreach (var cleanupHandler in cleanupHandlers)
        {
            string keyPath = string.Format("{0}\\{1}", VolumeCacheStoreKey, cleanupHandler.DefaultName);
            object evcInstance = Activator.CreateInstance(Type.GetTypeFromCLSID(cleanupHandler.HandlerGuid));
            using RegistryKey rKey = Registry.LocalMachine.OpenSubKey(keyPath, false);
            if (evcInstance is IEmptyVolumeCache2 ex2Instance)
            {
                int initRes = ex2Instance.InitializeEx(rKey.Handle.DangerousGetHandle(), targetDriveLetter, cleanupHandler.DefaultName, out IntPtr ppwszDisplayName, out IntPtr ppwszDescription, out IntPtr ppwszBtnText, out uint pdwFlags);
                if (initRes != 0)
                {
                    try { ex2Instance.Deactivate(out uint dummy); } catch { }
                    Marshal.FinalReleaseComObject(ex2Instance);
                }
                cleanupHandler.Instance = ex2Instance;
            }
            else
            {
                var vcInstance = (IEmptyVolumeCache)evcInstance;
                int initRes = vcInstance.Initialize(rKey.Handle.DangerousGetHandle(), targetDriveLetter, out IntPtr ppwszDisplayName, out IntPtr ppwszDescription, out uint pdwFlags);
                if (initRes != 0)
                {
                    try { vcInstance.Deactivate(out uint dummy); } catch { }
                    Marshal.FinalReleaseComObject(vcInstance);
                }
                cleanupHandler.Instance = vcInstance;
            }
        }
    }

    public static void DeactivateHandlers(List<CleanupHandler> cleanupHandlers)
    {
        foreach (var cleanupHandler in cleanupHandlers)
        {
            try { cleanupHandler.Instance.Deactivate(out uint dummy); } catch { }
            Marshal.FinalReleaseComObject(cleanupHandler.Instance);
        }
    }

    public static void UpdateHandlerStateFlag(CleanupHandler cleanupHandler)
    {
        using var rKey = Registry.LocalMachine.OpenSubKey(VolumeCacheStoreKey + cleanupHandler.DefaultName, true);
        rKey.SetValue("StateFlags", cleanupHandler.StateFlag ? 1 : 0);
    }

    // -------------------------------------------------------------------------
    // list-command support
    // -------------------------------------------------------------------------

    /// <summary>
    /// Probes a single cleanup handler and returns its full status, including
    /// handlers that fail to initialize.  Unlike <see cref="InitializeHandler"/>
    /// this method never returns <c>null</c> and always captures the HRESULT so
    /// that the caller can distinguish E_ACCESSDENIED from other failures.
    /// </summary>
    internal static HandlerProbeResult ProbeHandler(string volumeCacheName, string targetDriveLetter)
    {
        var probe = new HandlerProbeResult { RegistryName = volumeCacheName };

        using var rKey = Registry.LocalMachine.OpenSubKey(VolumeCacheStoreKey + volumeCacheName, false);
        if (rKey is null) return probe;

        probe.SelectedLastRun = (int)rKey.GetValue("StateFlags", 0) != 0;

        if (rKey.GetValue(null) is not string guidStr) return probe;
        Guid guid;
        try { guid = new Guid(guidStr); }
        catch { return probe; }

        // Attempt COM instantiation
        object comInstance;
        try { comInstance = Activator.CreateInstance(Type.GetTypeFromCLSID(guid)); }
        catch
        {
            probe.InitHResult = unchecked((int)0x80040154); // REGDB_E_CLASSNOTREG
            probe.DisplayName = ReadRegistryDisplayName(rKey, volumeCacheName);
            probe.Description = ReadRegistryDescription(rKey);
            return probe;
        }

        var callbacks = new EmptyVolumeCacheCallBacks();

        if (comInstance is IEmptyVolumeCache2 ev2)
        {
            probe.InitHResult = ev2.InitializeEx(
                rKey.Handle.DangerousGetHandle(), targetDriveLetter, volumeCacheName,
                out IntPtr pName, out IntPtr pDesc, out _, out uint flags);

            if (probe.InitHResult == 0)
            {
                probe.DisplayName = Marshal.PtrToStringAuto(pName) ?? volumeCacheName;
                probe.Description = Marshal.PtrToStringAuto(pDesc);
                probe.Flags       = (HandlerFlags)flags;
                probe.SpaceResult = ev2.GetSpaceUsed(out long space, callbacks);
                probe.BytesUsed   = space;
            }

            try { ev2.Deactivate(out _); } catch { }
            Marshal.FinalReleaseComObject(ev2);
        }
        else
        {
            var ev = (IEmptyVolumeCache)comInstance;
            probe.InitHResult = ev.Initialize(
                rKey.Handle.DangerousGetHandle(), targetDriveLetter,
                out IntPtr pName, out IntPtr pDesc, out uint flags);

            if (probe.InitHResult == 0)
            {
                probe.DisplayName = Marshal.PtrToStringAuto(pName) ?? volumeCacheName;
                probe.Description = Marshal.PtrToStringAuto(pDesc);
                probe.Flags       = (HandlerFlags)flags;
                probe.SpaceResult = ev.GetSpaceUsed(out long space, callbacks);
                probe.BytesUsed   = space;
            }

            try { ev.Deactivate(out _); } catch { }
            Marshal.FinalReleaseComObject(ev);
        }

        // Fallback names when COM returned nothing or init failed
        if (string.IsNullOrEmpty(probe.DisplayName))
            probe.DisplayName = ReadRegistryDisplayName(rKey, volumeCacheName);
        probe.Description ??= ReadRegistryDescription(rKey);

        return probe;
    }

    /// <summary>
    /// Reads the localized display name from the <c>display</c> registry value,
    /// or returns <paramref name="fallback"/> when the value is absent or empty.
    /// </summary>
    private static string ReadRegistryDisplayName(RegistryKey rKey, string fallback)
    {
        if (rKey.GetValue("display") is string indirect)
        {
            var sb = new StringBuilder(513);
            if (NativeMethods.SHLoadIndirectString(indirect, sb, 513, IntPtr.Zero) == 0 && sb.Length > 0)
                return sb.ToString();
        }
        return fallback;
    }

    /// <summary>
    /// Reads the localized description from the <c>Description</c> registry value,
    /// or returns <c>null</c> when absent or empty.
    /// </summary>
    private static string? ReadRegistryDescription(RegistryKey rKey)
    {
        if (rKey.GetValue("Description") is string indirect)
        {
            var sb = new StringBuilder(513);
            if (NativeMethods.SHLoadIndirectString(indirect, sb, 513, IntPtr.Zero) == 0 && sb.Length > 0)
                return sb.ToString();
        }
        return null;
    }
}
