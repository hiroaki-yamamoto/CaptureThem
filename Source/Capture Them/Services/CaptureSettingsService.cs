using CaptureThem.Interfaces;

namespace CaptureThem.Services;

/// <summary>
/// Provides default implementation for querying and updating Capture Them settings.
/// Bridges the domain services to <see cref="CaptureThemMod.Settings"/> with support for runtime testing overrides.
/// </summary>
public class CaptureSettingsService : ICaptureSettingsService
{
    private bool? overrideAutoCapture;
    private bool? overrideAllowHaulingMechanoids;
    private bool? overrideAllowMedicalMechanoids;

    /// <inheritdoc />
    public bool AutoCaptureDownedEnemiesAfterRaid
    {
        get => overrideAutoCapture ?? CaptureThemMod.Settings?.autoCaptureDownedEnemiesAfterRaid ?? true;
        set
        {
            if (CaptureThemMod.Settings != null)
            {
                CaptureThemMod.Settings.autoCaptureDownedEnemiesAfterRaid = value;
            }

            overrideAutoCapture = value;
        }
    }

    /// <inheritdoc />
    public bool AllowHaulingMechanoids
    {
        get => overrideAllowHaulingMechanoids ?? CaptureThemMod.Settings?.allowHaulingMechanoids ?? false;
        set
        {
            if (CaptureThemMod.Settings != null)
            {
                CaptureThemMod.Settings.allowHaulingMechanoids = value;
            }

            overrideAllowHaulingMechanoids = value;
        }
    }

    /// <inheritdoc />
    public bool AllowMedicalMechanoids
    {
        get => overrideAllowMedicalMechanoids ?? CaptureThemMod.Settings?.allowMedicalMechanoids ?? false;
        set
        {
            if (CaptureThemMod.Settings != null)
            {
                CaptureThemMod.Settings.allowMedicalMechanoids = value;
            }

            overrideAllowMedicalMechanoids = value;
        }
    }
}
