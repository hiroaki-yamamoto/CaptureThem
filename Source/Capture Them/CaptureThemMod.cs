using CaptureThem.Services;
using UnityEngine;
using Verse;

namespace CaptureThem;

/// <summary>
/// Root Mod entry point for Capture Them mod.
/// Exposes mod configuration settings to the RimWorld Mod Options menu.
/// </summary>
public class CaptureThemMod : Mod
{
    /// <summary>
    /// Gets the current loaded settings instance for Capture Them.
    /// </summary>
    public static CaptureThemSettings Settings { get; private set; } = null!;

    /// <summary>
    /// Initializes a new instance of the <see cref="CaptureThemMod"/> class.
    /// Automatically invoked by RimWorld on assembly load.
    /// </summary>
    /// <param name="content">The mod content pack descriptor provided by RimWorld.</param>
    public CaptureThemMod(ModContentPack content)
        : base(content)
    {
        Settings = GetSettings<CaptureThemSettings>();
    }

    /// <inheritdoc />
    public override string SettingsCategory()
    {
        return "CaptureThem_ModName".Translate();
    }

    /// <inheritdoc />
    public override void DoSettingsWindowContents(Rect inRect)
    {
        base.DoSettingsWindowContents(inRect);

        var listingStandard = new Listing_Standard();
        listingStandard.Begin(inRect);

        listingStandard.CheckboxLabeled(
            "CaptureThem_AutoCaptureAfterRaid_Label".Translate(),
            ref Settings.autoCaptureDownedEnemiesAfterRaid,
            "CaptureThem_AutoCaptureAfterRaid_Desc".Translate());

        if (CaptureThemServices.MechanoidCaptureService.IsBiotechActive)
        {
            var previousAllowHauling = Settings.allowHaulingMechanoids;
            var previousAllowMedical = Settings.allowMedicalMechanoids;

            listingStandard.Gap();
            listingStandard.CheckboxLabeled(
                "CaptureThem_AllowHaulingMechanoids_Label".Translate(),
                ref Settings.allowHaulingMechanoids,
                "CaptureThem_AllowHaulingMechanoids_Desc".Translate());

            listingStandard.CheckboxLabeled(
                "CaptureThem_AllowMedicalMechanoids_Label".Translate(),
                ref Settings.allowMedicalMechanoids,
                "CaptureThem_AllowMedicalMechanoids_Desc".Translate());

            if (previousAllowHauling != Settings.allowHaulingMechanoids ||
                previousAllowMedical != Settings.allowMedicalMechanoids)
            {
                CaptureThemServices.MechanoidCaptureService.ApplySettings();
            }
        }

        listingStandard.End();
    }

    /// <inheritdoc />
    public override void WriteSettings()
    {
        base.WriteSettings();
        CaptureThemServices.MechanoidCaptureService.ApplySettings();
    }
}
