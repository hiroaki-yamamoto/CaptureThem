using CaptureThem.Core.Logic;
using ICaptureSettingsService = CaptureThem.Interfaces.ICaptureSettingsService;

namespace CaptureThem.Services;

/// <summary>
/// RimWorld adapter implementing <see cref="ICaptureSettingsService"/>.
/// Delegates settings state and fallback rules to <see cref="CaptureSettingsManager"/>
/// backed directly by <see cref="CaptureThemMod.Settings"/> with zero wrapper allocations.
/// </summary>
public class CaptureSettingsService : ICaptureSettingsService
{
    private readonly CaptureSettingsManager manager;

    /// <summary>
    /// Initializes a new instance of the <see cref="CaptureSettingsService"/> class.
    /// </summary>
    public CaptureSettingsService()
    {
        manager = new CaptureSettingsManager(static () => CaptureThemMod.Settings);
    }

    /// <inheritdoc />
    public bool AutoCaptureDownedEnemiesAfterRaid
    {
        get => manager.AutoCaptureDownedEnemiesAfterRaid;
        set => manager.AutoCaptureDownedEnemiesAfterRaid = value;
    }

    /// <inheritdoc />
    public bool AllowHaulingMechanoids
    {
        get => manager.AllowHaulingMechanoids;
        set => manager.AllowHaulingMechanoids = value;
    }

    /// <inheritdoc />
    public bool AllowMedicalMechanoids
    {
        get => manager.AllowMedicalMechanoids;
        set => manager.AllowMedicalMechanoids = value;
    }
}
