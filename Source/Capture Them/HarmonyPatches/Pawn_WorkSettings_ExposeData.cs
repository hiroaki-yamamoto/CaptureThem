using CaptureThem.Services;
using HarmonyLib;
using RimWorld;
using Verse;

namespace CaptureThem.HarmonyPatches;

/// <summary>
/// Harmony postfix patch for <see cref="Pawn_WorkSettings.ExposeData"/>.
/// Synchronizes colony mechanoid work settings after loading a saved game so that
/// Capture work reflects the current mod configuration.
/// </summary>
[HarmonyPatch(typeof(Pawn_WorkSettings), nameof(Pawn_WorkSettings.ExposeData))]
public static class Pawn_WorkSettings_ExposeData
{
    /// <summary>
    /// Postfix patch executed after work settings data is exposed during save/load.
    /// </summary>
    /// <param name="___pawn">The pawn field injected by Harmony from the target instance.</param>
    public static void Postfix(Pawn ___pawn)
    {
        if (Scribe.mode == LoadSaveMode.PostLoadInit && ___pawn != null)
        {
            CaptureThemServices.MechanoidCaptureService.SyncPawnWorkSettings(___pawn);
        }
    }
}
