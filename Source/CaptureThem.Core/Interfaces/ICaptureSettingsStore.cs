namespace CaptureThem.Core.Interfaces;

/// <summary>
/// Abstraction for persistent settings storage backing <see cref="ICaptureSettingsService"/>.
/// Implemented in the RimWorld integration layer to bridge <c>CaptureThemMod.Settings</c>.
/// </summary>
public interface ICaptureSettingsStore
{
    /// <summary>
    /// Gets or sets whether downed hostile pawns are automatically designated for capture after a raid.
    /// </summary>
    bool AutoCaptureDownedEnemiesAfterRaid { get; set; }

    /// <summary>
    /// Gets or sets whether hauling-capable mechanoids can perform Capture work.
    /// </summary>
    bool AllowHaulingMechanoids { get; set; }

    /// <summary>
    /// Gets or sets whether medical-capable mechanoids can perform Capture work.
    /// </summary>
    bool AllowMedicalMechanoids { get; set; }
}
