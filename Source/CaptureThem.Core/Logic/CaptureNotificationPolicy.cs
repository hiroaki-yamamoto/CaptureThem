using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Models;

namespace CaptureThem.Core.Logic;

/// <summary>
/// Default pure-logic implementation of <see cref="ICaptureNotificationPolicy"/>.
/// Evaluates when faction anger warnings and missing prisoner bed alerts should be triggered.
/// </summary>
public sealed class CaptureNotificationPolicy : ICaptureNotificationPolicy
{
    /// <inheritdoc />
    public bool ShouldWarnFactionAnger(FactionWarningSnapshot? victim)
    {
        if (victim is not { } value)
        {
            return false;
        }

        return value.HasFaction &&
               !value.IsPlayerFaction &&
               !value.IsFactionHidden &&
               !value.IsHostileToPlayer &&
               !value.IsPrisonerOfColony &&
               value.IsHumanlike;
    }

    /// <inheritdoc />
    public bool ShouldNotifyNoPrisonerBed(bool hasVictim)
    {
        return hasVictim;
    }

    /// <inheritdoc />
    public bool ShouldNotifyAutoCapturedEnemies(int designatedCount)
    {
        return designatedCount > 0;
    }
}
