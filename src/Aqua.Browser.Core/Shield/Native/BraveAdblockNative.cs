namespace Aqua.Browser.Core.Shield.Native;

using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

public sealed record NativeNetworkDecision(bool Matched, bool Important, string? Redirect);

/// <summary>
/// SafeHandle wrapper ensuring native `aqua_adblock_ffi.dll` engine handles are always released.
/// </summary>
public sealed class AquaAdblockSafeHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    public AquaAdblockSafeHandle() : base(ownsHandle: true) { }

    protected override bool ReleaseHandle()
    {
        BraveAdblockNative.aqua_adblock_destroy(handle);
        return true;
    }
}

/// <summary>
/// Thin P/Invoke interop adapter over the native `brave/adblock-rust` C-ABI bridge
/// (`native/aqua-adblock-ffi`). Contains zero custom rule-matching logic.
/// Reports unavailability truthfully if the native DLL is not present or fails to load.
/// </summary>
public sealed class BraveAdblockNative : IDisposable
{
    private const string DllName = "aqua_adblock_ffi";

    public const int Ok = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeNetworkCheckResult
    {
        public int Matched;
        public int Important;
        public IntPtr Redirect;
    }

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    private static extern int aqua_adblock_create(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string rulesUtf8,
        out AquaAdblockSafeHandle outHandle);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    private static extern int aqua_adblock_check_network(
        AquaAdblockSafeHandle handle,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string urlUtf8,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string sourceUrlUtf8,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string requestTypeUtf8,
        out NativeNetworkCheckResult outResult);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    private static extern int aqua_adblock_cosmetic_resources(
        AquaAdblockSafeHandle handle,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string urlUtf8,
        out IntPtr outJson);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    private static extern void aqua_adblock_free_string(IntPtr ptr);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
    internal static extern void aqua_adblock_destroy(IntPtr handle);

    private readonly AquaAdblockSafeHandle _handle;
    private bool _disposed;

    private BraveAdblockNative(AquaAdblockSafeHandle handle) => _handle = handle;

    /// <summary>
    /// Attempts to initialize the native Brave Adblock Rust engine.
    /// Returns false with a descriptive error if the DLL is missing or incompatible.
    /// </summary>
    public static bool TryCreate(
        string filterListText,
        out BraveAdblockNative? engine,
        out string? error)
    {
        engine = null;
        error = null;

        try
        {
            var code = aqua_adblock_create(filterListText ?? string.Empty, out var handle);
            if (code != Ok || handle.IsInvalid)
            {
                handle.Dispose();
                error = $"aqua_adblock_create failed with error code {code}.";
                return false;
            }

            engine = new BraveAdblockNative(handle);
            return true;
        }
        catch (DllNotFoundException ex)
        {
            error = $"Native library '{DllName}.dll' was not found. Build native/aqua-adblock-ffi first. ({ex.Message})";
            return false;
        }
        catch (BadImageFormatException ex)
        {
            error = $"Native library '{DllName}.dll' architecture mismatch. ({ex.Message})";
            return false;
        }
        catch (EntryPointNotFoundException ex)
        {
            error = $"Native library '{DllName}.dll' is missing a required C-ABI export. ({ex.Message})";
            return false;
        }
    }

    public NativeNetworkDecision CheckNetwork(string url, string sourceUrl, string requestType)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var code = aqua_adblock_check_network(_handle, url, sourceUrl, requestType, out var result);
        if (code != Ok)
        {
            return new NativeNetworkDecision(Matched: false, Important: false, Redirect: null);
        }

        string? redirect = null;
        if (result.Redirect != IntPtr.Zero)
        {
            try
            {
                redirect = Marshal.PtrToStringUTF8(result.Redirect);
            }
            finally
            {
                aqua_adblock_free_string(result.Redirect);
            }
        }

        return new NativeNetworkDecision(
            Matched: result.Matched != 0,
            Important: result.Important != 0,
            Redirect: redirect);
    }

    public string? GetCosmeticResourcesJson(string pageUrl)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var code = aqua_adblock_cosmetic_resources(_handle, pageUrl, out var jsonPtr);
        if (code != Ok || jsonPtr == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            return Marshal.PtrToStringUTF8(jsonPtr);
        }
        finally
        {
            aqua_adblock_free_string(jsonPtr);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _handle.Dispose();
    }
}
