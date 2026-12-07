using System;
using CaptureThem.Core.Interfaces;

namespace CaptureThem.Core.Logic;

/// <summary>
/// Manages Capture Them settings with default fallbacks, optional persistent backing store synchronization,
/// and runtime override support for isolated unit testing.
/// </summary>
public sealed class CaptureSettingsManager : ICaptureSettingsService
{
    /// <summary>
    /// Default value for <see cref="AutoCaptureDownedEnemiesAfterRaid"/> when no backing store or override is set.
    /// </summary>
    public const bool DefaultAutoCaptureDownedEnemiesAfterRaid = true;

    /// <summary>
    /// Default value for <see cref="AllowHaulingMechanoids"/> when no backing store or override is set.
    /// </summary>
    public const bool DefaultAllowHaulingMechanoids = false;

    /// <summary>
    /// Default value for <see cref="AllowMedicalMechanoids"/> when no backing store or override is set.
    /// </summary>
    public const bool DefaultAllowMedicalMechanoids = false;

    private readonly Func<ICaptureSettingsStore?> storeAccessor;
    private bool fallbackAutoCapture = DefaultAutoCaptureDownedEnemiesAfterRaid;
    private bool fallbackAllowHaulingMechanoids = DefaultAllowHaulingMechanoids;
    private bool fallbackAllowMedicalMechanoids = DefaultAllowMedicalMechanoids;

    /// <summary>
    /// Initializes a new instance of the <see cref="CaptureSettingsManager"/> class.
    /// </summary>
    /// <param name="storeAccessor">Optional delegate returning the persistent settings store, or <c>null</c> for in-memory operation.</param>
    public CaptureSettingsManager(Func<ICaptureSettingsStore?>? storeAccessor = null)
    {
        this.storeAccessor = storeAccessor ?? (() => null);
    }

    /// <inheritdoc />
    public bool AutoCaptureDownedEnemiesAfterRaid
    {
        get => storeAccessor()?.AutoCaptureDownedEnemiesAfterRaid ?? fallbackAutoCapture;
        set
        {
            var store = storeAccessor();
            if (store != null)
            {
                store.AutoCaptureDownedEnemiesAfterRaid = value;
            }
            else
            {
                fallbackAutoCapture = value;
            }
        }
    }

    /// <inheritdoc />
    public bool AllowHaulingMechanoids
    {
        get => storeAccessor()?.AllowHaulingMechanoids ?? fallbackAllowHaulingMechanoids;
        set
        {
            var store = storeAccessor();
            if (store != null)
            {
                store.AllowHaulingMechanoids = value;
            }
            else
            {
                fallbackAllowHaulingMechanoids = value;
            }
        }
    }

    /// <inheritdoc />
    public bool AllowMedicalMechanoids
    {
        get => storeAccessor()?.AllowMedicalMechanoids ?? fallbackAllowMedicalMechanoids;
        set
        {
            var store = storeAccessor();
            if (store != null)
            {
                store.AllowMedicalMechanoids = value;
            }
            else
            {
                fallbackAllowMedicalMechanoids = value;
            }
        }
    }
}
