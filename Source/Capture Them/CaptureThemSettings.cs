using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Logic;
using Verse;

namespace CaptureThem;

/// <summary>
/// Persistent settings configuration for the Capture Them mod.
/// Serialized and restored via RimWorld's Scribe engine and directly implements
/// <see cref="ICaptureSettingsStore"/> to avoid wrapper allocations on read/write.
/// </summary>
public class CaptureThemSettings : ModSettings, ICaptureSettingsStore
{
    /// <summary>
    /// Backing field for whether downed hostile pawns should be automatically captured after a raid ends.
    /// Default is <see cref="CaptureSettingsManager.DefaultAutoCaptureDownedEnemiesAfterRaid"/>.
    /// </summary>
    public bool autoCaptureDownedEnemiesAfterRaid = CaptureSettingsManager.DefaultAutoCaptureDownedEnemiesAfterRaid;

    /// <summary>
    /// Backing field for whether mechanoids capable of hauling can perform Capture work when Biotech is active.
    /// Default is <see cref="CaptureSettingsManager.DefaultAllowHaulingMechanoids"/>.
    /// </summary>
    public bool allowHaulingMechanoids = CaptureSettingsManager.DefaultAllowHaulingMechanoids;

    /// <summary>
    /// Backing field for whether mechanoids capable of medical work can perform Capture work when Biotech is active.
    /// Default is <see cref="CaptureSettingsManager.DefaultAllowMedicalMechanoids"/>.
    /// </summary>
    public bool allowMedicalMechanoids = CaptureSettingsManager.DefaultAllowMedicalMechanoids;

    /// <inheritdoc />
    bool ICaptureSettingsStore.AutoCaptureDownedEnemiesAfterRaid
    {
        get => autoCaptureDownedEnemiesAfterRaid;
        set => autoCaptureDownedEnemiesAfterRaid = value;
    }

    /// <inheritdoc />
    bool ICaptureSettingsStore.AllowHaulingMechanoids
    {
        get => allowHaulingMechanoids;
        set => allowHaulingMechanoids = value;
    }

    /// <inheritdoc />
    bool ICaptureSettingsStore.AllowMedicalMechanoids
    {
        get => allowMedicalMechanoids;
        set => allowMedicalMechanoids = value;
    }

    /// <inheritdoc />
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(
            ref autoCaptureDownedEnemiesAfterRaid,
            "autoCaptureDownedEnemiesAfterRaid",
            CaptureSettingsManager.DefaultAutoCaptureDownedEnemiesAfterRaid);
        Scribe_Values.Look(
            ref allowHaulingMechanoids,
            "allowHaulingMechanoids",
            CaptureSettingsManager.DefaultAllowHaulingMechanoids);
        Scribe_Values.Look(
            ref allowMedicalMechanoids,
            "allowMedicalMechanoids",
            CaptureSettingsManager.DefaultAllowMedicalMechanoids);
    }
}
