namespace CaptureThem.Interfaces;

/// <summary>
/// Defines access to configuration settings for the Capture Them mod.
/// Inherits <see cref="Core.Interfaces.ICaptureSettingsService"/> so domain logic in <c>CaptureThem.Core</c>
/// and RimWorld adapters share a single settings contract.
/// </summary>
public interface ICaptureSettingsService : Core.Interfaces.ICaptureSettingsService
{
}
