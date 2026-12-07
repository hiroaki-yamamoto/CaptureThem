using Verse;

namespace CaptureThem.Interfaces;

/// <summary>
/// Defines operations for configuring and synchronizing Biotech mechanoid capture capabilities.
/// Evaluates mechanoid work types and ensures capture work is applied without duplication.
/// </summary>
public interface IMechanoidCaptureService
{
    /// <summary>
    /// Gets a value indicating whether the RimWorld Biotech expansion is currently active.
    /// </summary>
    bool IsBiotechActive { get; }

    /// <summary>
    /// Determines whether the specified <see cref="ThingDef"/> represents a mechanoid capable of hauling.
    /// </summary>
    /// <param name="thingDef">The thing definition to inspect.</param>
    /// <returns><c>true</c> if the definition is a mechanoid with hauling work enabled; otherwise, <c>false</c>.</returns>
    bool IsHaulingMechanoid(ThingDef? thingDef);

    /// <summary>
    /// Determines whether the specified <see cref="ThingDef"/> represents a mechanoid capable of medical work.
    /// </summary>
    /// <param name="thingDef">The thing definition to inspect.</param>
    /// <returns><c>true</c> if the definition is a mechanoid with doctor/medical work enabled; otherwise, <c>false</c>.</returns>
    bool IsMedicalMechanoid(ThingDef? thingDef);

    /// <summary>
    /// Determines whether Capture work should currently be enabled for the specified mechanoid definition
    /// according to active mod settings and Biotech availability.
    /// </summary>
    /// <param name="thingDef">The thing definition to evaluate.</param>
    /// <returns><c>true</c> if capture work should be enabled for this mechanoid; otherwise, <c>false</c>.</returns>
    bool ShouldEnableCaptureForMechanoid(ThingDef? thingDef);

    /// <summary>
    /// Applies current mechanoid capture settings to all loaded mechanoid <see cref="ThingDef"/>s
    /// and synchronizes any active colony mechanoids in the current game.
    /// Guarantees that capture work is never duplicated on mechanoids possessing multiple eligible capabilities.
    /// </summary>
    void ApplySettings();

    /// <summary>
    /// Synchronizes an individual pawn's work settings with the current mechanoid capture configuration.
    /// Safe to call for non-mechanoid or uninitialized pawns.
    /// </summary>
    /// <param name="pawn">The pawn whose work settings should be synchronized.</param>
    void SyncPawnWorkSettings(Pawn? pawn);
}
