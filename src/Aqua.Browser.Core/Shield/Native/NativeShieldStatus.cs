namespace Aqua.Browser.Core.Shield.Native;

/// <summary>
/// Truthful state of the native brave/adblock-rust engine. Aqua never reports
/// protection as active when the native library failed to load.
/// </summary>
public sealed record NativeShieldStatus(bool Loaded, string? Error, int FilterLines)
{
    public static NativeShieldStatus Unavailable(string error) => new(false, error, 0);

    public string Describe() => Loaded
        ? $"brave/adblock-rust native engine loaded ({FilterLines} filter lines)"
        : "managed fallback engine - native library not loaded: " + (Error ?? "unknown error");
}
