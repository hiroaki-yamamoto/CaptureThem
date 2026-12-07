using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Logic;
using ICaptureSettingsService = CaptureThem.Interfaces.ICaptureSettingsService;

namespace CaptureThem.Services;

/// <summary>
/// RimWorld adapter implementing <see cref="ICaptureSettingsService"/>.
/// Delegates settings state and fallback rules to <see cref="CaptureSettingsManager"/>
/// while synchronizing writes with <see cref="CaptureThemMod.Settings"/>.
/// </summary>
public class CaptureSettingsService : ICaptureSettingsService
{
    private readonly CaptureSettingsManager manager;

    /// <summary>
    /// Initializes a new instance of the <see cref="CaptureSettingsService"/> class.
    /// </summary>
    public CaptureSettingsService()
    {
        manager = new CaptureSettingsManager(static () =>
            CaptureThemMod.Settings != null ? new RimWorldCaptureSettingsStore(CaptureThemMod.Settings) : null);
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

    private sealed class RimWorldCaptureSettingsStore : ICaptureSettingsStore
    {
        private readonly CaptureThemSettings settings;

        public RimWorldCaptureSettingsStore(CaptureThemSettings settings)
        {
            this.settings = settings;
        }

        public bool AutoCaptureDownedEnemiesAfterRaid
        {
            get => settings.autoCaptureDownedEnemiesAfterRaid;
            set => settings.autoCaptureDownedEnemiesAfterRaid = value;
        }

        public bool AllowHaulingMechanoids
        {
            get => settings.allowHaulingMechanoids;
            set => settings.allowHaulingMechanoids = value;
        }

        public bool AllowMedicalMechanoids
        {
            get => settings.allowMedicalMechanoids;
            set => settings.allowMedicalMechanoids = value;
        }
    }
}
