namespace Aqua.Browser.Core.Shield.Policy;

/// <summary>Protection profile for Aqua Shield.</summary>
public enum ProtectionLevel
{
    /// <summary>Strong practical protection with high site compatibility (default).</summary>
    Balanced = 0,

    /// <summary>More aggressive blocking; some sites may break. Optional, opt-in.</summary>
    Strict = 1
}
