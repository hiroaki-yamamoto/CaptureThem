using System;
using CaptureThem.Core.Models;

namespace CaptureThem.Core.Logic;

/// <summary>
/// Pure-logic decision handler for Harmony patch event callbacks.
/// Decouples event routing rules from Harmony attributes and RimWorld types.
/// </summary>
public sealed class CaptureHarmonyEventCoordinator
{
    /// <summary>
    /// Handles a pawn's guest status transition.
    /// Removes any capture designation when transitioning to <see cref="CaptureGuestStatus.Prisoner"/>;
    /// otherwise invalidates the prisoner bed negative cache because a bed may have freed up.
    /// </summary>
    /// <param name="guestStatus">The newly assigned guest status.</param>
    /// <param name="removeDesignation">Action removing the pawn's capture designation.</param>
    /// <param name="invalidateBedCache">Action invalidating the prisoner bed cache for the pawn's map.</param>
    public void HandleGuestStatusChanged(
        CaptureGuestStatus guestStatus,
        Action removeDesignation,
        Action invalidateBedCache)
    {
        ArgumentNullException.ThrowIfNull(removeDesignation);
        ArgumentNullException.ThrowIfNull(invalidateBedCache);

        if (guestStatus == CaptureGuestStatus.Prisoner)
        {
            removeDesignation();
        }
        else
        {
            invalidateBedCache();
        }
    }

    /// <summary>
    /// Handles save/load data exposure for a pawn's work settings.
    /// Triggers mechanoid work synchronization only during post-load initialization when a pawn is present.
    /// </summary>
    /// <param name="isPostLoadInit">Whether RimWorld's Scribe mode is <c>PostLoadInit</c>.</param>
    /// <param name="hasPawn">Whether a non-null pawn instance was provided.</param>
    /// <param name="syncPawnWorkSettings">Action synchronizing the pawn's work settings.</param>
    public void HandleWorkSettingsExposeData(
        bool isPostLoadInit,
        bool hasPawn,
        Action syncPawnWorkSettings)
    {
        ArgumentNullException.ThrowIfNull(syncPawnWorkSettings);

        if (isPostLoadInit && hasPawn)
        {
            syncPawnWorkSettings();
        }
    }
}
