using CaptureThem.Core.Models;

namespace CaptureThem.Core.Interfaces;

/// <summary>
/// Pure domain policy determining when capture-related player notifications should be raised.
/// </summary>
public interface ICaptureNotificationPolicy
{
    /// <summary>
    /// Determines whether designating the victim will anger a non-hostile faction and requires a warning.
    /// </summary>
    /// <param name="victim">Snapshot of the victim pawn, or <c>null</c>.</param>
    /// <returns><c>true</c> if a faction anger warning should be shown; otherwise, <c>false</c>.</returns>
    bool ShouldWarnFactionAnger(FactionWarningSnapshot? victim);

    /// <summary>
    /// Determines whether a "no prisoner bed available" alert should be displayed.
    /// </summary>
    /// <param name="hasVictim">Whether a non-null victim pawn is provided.</param>
    /// <returns><c>true</c> if the alert should be displayed; otherwise, <c>false</c>.</returns>
    bool ShouldNotifyNoPrisonerBed(bool hasVictim);
}
