using System.Reflection;
using CaptureThem.Services;
using HarmonyLib;
using Verse;

namespace CaptureThem;

/// <summary>
/// Static initialization handler executing on RimWorld startup.
/// Applies Harmony patches defined within the assembly and initializes mechanoid capture settings.
/// </summary>
[StaticConstructorOnStartup]
public static class StartUp
{
    static StartUp()
    {
        new Harmony("CaptureThem.patch").PatchAll(Assembly.GetExecutingAssembly());
        CaptureThemServices.MechanoidCaptureService.ApplySettings();
    }
}
