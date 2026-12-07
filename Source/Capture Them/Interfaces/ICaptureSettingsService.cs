namespace CaptureThem.Interfaces;

/// <summary>
/// Defines access to configuration settings for the Capture Them mod.
/// Facilitates Dependency Inversion by decoupling domain services and UI from the concrete ModSettings implementation.
/// </summary>
public interface ICaptureSettingsService
{
    /// <summary>
    /// Gets or sets a value indicating whether eligible downed enemy pawns should be automatically
    /// designated for capture once an enemy raid on the colony concludes.
    /// </summary>
    bool AutoCaptureDownedEnemiesAfterRaid { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether mechanoids capable of hauling should be allowed
    /// to perform Capture work when Biotech is active.
    /// </summary>
    bool AllowHaulingMechanoids { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether mechanoids capable of medical work should be allowed
    /// to perform Capture work when Biotech is active.
    /// </summary>
    bool AllowMedicalMechanoids { get; set; }
}
