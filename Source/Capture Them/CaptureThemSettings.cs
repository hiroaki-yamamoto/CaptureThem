using Verse;

namespace CaptureThem;

/// <summary>
/// Persistent settings configuration for the Capture Them mod.
/// Serialized and restored via RimWorld's Scribe engine.
/// </summary>
public class CaptureThemSettings : ModSettings
{
    /// <summary>
    /// Backing store for whether downed hostile pawns should be automatically captured after a raid ends.
    /// Default is <c>true</c>.
    /// </summary>
    public bool autoCaptureDownedEnemiesAfterRaid = true;

    /// <summary>
    /// Backing store for whether mechanoids capable of hauling can perform Capture work when Biotech is active.
    /// Default is <c>false</c>.
    /// </summary>
    public bool allowHaulingMechanoids = false;

    /// <summary>
    /// Backing store for whether mechanoids capable of medical work can perform Capture work when Biotech is active.
    /// Default is <c>false</c>.
    /// </summary>
    public bool allowMedicalMechanoids = false;

    /// <inheritdoc />
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref autoCaptureDownedEnemiesAfterRaid, "autoCaptureDownedEnemiesAfterRaid", true);
        Scribe_Values.Look(ref allowHaulingMechanoids, "allowHaulingMechanoids", false);
        Scribe_Values.Look(ref allowMedicalMechanoids, "allowMedicalMechanoids", false);
    }
}
