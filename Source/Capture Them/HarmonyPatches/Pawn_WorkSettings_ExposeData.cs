using CaptureThem.Core.Logic;
using CaptureThem.Services;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CaptureThem.HarmonyPatches;

/// <summary>
/// Harmony postfix patch for <see cref="Pawn_WorkSettings.ExposeData"/>.
/// Delegates post-load synchronization gating to <see cref="CaptureHarmonyEventCoordinator"/>.
/// </summary>
[HarmonyPatch(typeof(Pawn_WorkSettings), nameof(Pawn_WorkSettings.ExposeData))]
public static class Pawn_WorkSettings_ExposeData
{
    private static readonly CaptureHarmonyEventCoordinator Coordinator = new();

    /// <summary>
    /// Postfix patch executed after work settings data is exposed during save/load.
    /// </summary>
    /// <param name="___pawn">The pawn field injected by Harmony from the target instance.</param>
    public static void Postfix(Pawn ___pawn)
    {
        Coordinator.HandleWorkSettingsExposeData(
            isPostLoadInit: Scribe.mode == LoadSaveMode.PostLoadInit,
            hasPawn: ___pawn != null,
            syncPawnWorkSettings: () => CaptureThemServices.MechanoidCaptureService.SyncPawnWorkSettings(___pawn));
    }
}
