using CaptureThem.Core.Logic;
using CaptureThem.Core.Models;
using CaptureThem.Services;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CaptureThem.HarmonyPatches;

/// <summary>
/// Harmony postfix patch for <see cref="Pawn_GuestTracker.SetGuestStatus"/>.
/// Delegates status-transition routing to <see cref="CaptureHarmonyEventCoordinator"/>.
/// </summary>
[HarmonyPatch(typeof(Pawn_GuestTracker), nameof(Pawn_GuestTracker.SetGuestStatus))]
public static class Pawn_GuestTracker_SetGuestStatus
{
    private static readonly CaptureHarmonyEventCoordinator Coordinator = new();

    /// <summary>
    /// Postfix patch invoked after guest status has been updated.
    /// </summary>
    /// <param name="___pawn">The pawn field injected by Harmony from the target instance.</param>
    /// <param name="guestStatus">The new guest status applied to the pawn.</param>
    public static void Postfix(Pawn ___pawn, GuestStatus guestStatus)
    {
        var mappedStatus = guestStatus switch
        {
            GuestStatus.Prisoner => CaptureGuestStatus.Prisoner,
            GuestStatus.Slave => CaptureGuestStatus.Slave,
            _ => CaptureGuestStatus.Guest
        };

        Coordinator.HandleGuestStatusChanged(
            mappedStatus,
            removeDesignation: () => CaptureThemServices.DesignationService.TryRemoveDesignation(___pawn),
            invalidateBedCache: () => CaptureThemServices.BedAssignmentService.InvalidateBedCache(___pawn?.Map ?? ___pawn?.MapHeld));
    }
}
