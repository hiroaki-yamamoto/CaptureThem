using System.Collections.Generic;

namespace CaptureThem.Core.Interfaces;

/// <summary>
/// Provides access to active colony mechanoid pawns and their per-pawn work priority settings.
/// Segregated from definition catalog access to adhere to the Interface Segregation Principle.
/// </summary>
/// <typeparam name="TDef">The definition type representing races or things (e.g., RimWorld <c>ThingDef</c>).</typeparam>
/// <typeparam name="TWorkType">The work type definition type (e.g., RimWorld <c>WorkTypeDef</c>).</typeparam>
/// <typeparam name="TPawn">The pawn type (e.g., RimWorld <c>Pawn</c>).</typeparam>
public interface IMechanoidPawnWorkAdapter<TDef, TWorkType, TPawn>
    where TDef : class
    where TWorkType : class
    where TPawn : class
{
    /// <summary>
    /// Gets the default work priority applied when enabling Capture work on a colony mechanoid.
    /// </summary>
    int DefaultWorkPriority { get; }

    /// <summary>
    /// Enumerates all active living pawns belonging to the player faction.
    /// </summary>
    /// <returns>An enumerable sequence of player-faction pawns.</returns>
    IEnumerable<TPawn> GetPlayerPawns();

    /// <summary>
    /// Determines whether the specified pawn is a colony-controlled mechanoid.
    /// </summary>
    /// <param name="pawn">The pawn to inspect.</param>
    /// <returns><c>true</c> if <paramref name="pawn"/> is a colony mechanoid; otherwise, <c>false</c>.</returns>
    bool IsColonyMech(TPawn pawn);

    /// <summary>
    /// Determines whether the specified pawn has initialized work settings.
    /// </summary>
    /// <param name="pawn">The pawn to inspect.</param>
    /// <returns><c>true</c> if work settings are initialized; otherwise, <c>false</c>.</returns>
    bool IsWorkSettingsInitialized(TPawn pawn);

    /// <summary>
    /// Retrieves the definition associated with the specified pawn.
    /// </summary>
    /// <param name="pawn">The pawn to inspect.</param>
    /// <returns>The pawn's definition, or <c>null</c> if unavailable.</returns>
    TDef? GetPawnDef(TPawn pawn);

    /// <summary>
    /// Notifies the pawn that its cached disabled work types may have changed.
    /// </summary>
    /// <param name="pawn">The pawn to notify.</param>
    void NotifyDisabledWorkTypesChanged(TPawn pawn);

    /// <summary>
    /// Determines whether the specified work type is currently disabled for the pawn.
    /// </summary>
    /// <param name="pawn">The pawn to inspect.</param>
    /// <param name="workType">The work type to check.</param>
    /// <returns><c>true</c> if the work type is disabled; otherwise, <c>false</c>.</returns>
    bool IsWorkTypeDisabled(TPawn pawn, TWorkType workType);

    /// <summary>
    /// Reads the pawn's current work priority for the specified work type.
    /// </summary>
    /// <param name="pawn">The pawn to inspect.</param>
    /// <param name="workType">The work type to query.</param>
    /// <returns>The numeric work priority (<c>0</c> indicates disabled/inactive).</returns>
    int GetWorkPriority(TPawn pawn, TWorkType workType);

    /// <summary>
    /// Assigns a work priority for the specified work type on the pawn.
    /// </summary>
    /// <param name="pawn">The pawn to update.</param>
    /// <param name="workType">The work type to update.</param>
    /// <param name="priority">The priority value to assign.</param>
    void SetWorkPriority(TPawn pawn, TWorkType workType, int priority);

    /// <summary>
    /// Disables the specified work type on the pawn.
    /// </summary>
    /// <param name="pawn">The pawn to update.</param>
    /// <param name="workType">The work type to disable.</param>
    void DisableWorkType(TPawn pawn, TWorkType workType);
}
