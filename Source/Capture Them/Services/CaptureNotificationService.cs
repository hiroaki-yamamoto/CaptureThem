using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Logic;
using CaptureThem.Core.Models;
using CaptureThem.Interfaces;
using RimWorld;
using Verse;

namespace CaptureThem.Services;

/// <summary>
/// RimWorld adapter implementing <see cref="ICaptureNotificationService"/>.
/// Delegates notification decision rules to <see cref="ICaptureNotificationPolicy"/> and renders messages via RimWorld's <see cref="Messages"/>.
/// </summary>
public class CaptureNotificationService : ICaptureNotificationService
{
    private readonly ICaptureNotificationPolicy policy;

    /// <summary>
    /// Initializes a new instance of the <see cref="CaptureNotificationService"/> class.
    /// </summary>
    /// <param name="policy">Optional pure notification policy override.</param>
    public CaptureNotificationService(ICaptureNotificationPolicy? policy = null)
    {
        this.policy = policy ?? new CaptureNotificationPolicy();
    }

    /// <inheritdoc />
    public void WarnIfCapturingWillAngerFaction(Pawn victim)
    {
        if (victim?.Faction == null)
        {
            return;
        }

        var snapshot = new FactionWarningSnapshot(
            HasFaction: true,
            IsPlayerFaction: victim.Faction == Faction.OfPlayer,
            IsFactionHidden: victim.Faction.Hidden,
            IsHostileToPlayer: victim.Faction.HostileTo(Faction.OfPlayer),
            IsPrisonerOfColony: victim.IsPrisonerOfColony,
            IsHumanlike: victim.RaceProps?.Humanlike == true);

        if (policy.ShouldWarnFactionAnger(snapshot))
        {
            Messages.Message(
                "MessageCapturingWillAngerFaction".Translate(victim.Named("PAWN")).AdjustedFor(victim),
                victim,
                MessageTypeDefOf.CautionInput,
                false);
        }
    }

    /// <inheritdoc />
    public void NotifyNoPrisonerBedAvailable(Pawn victim)
    {
        if (!policy.ShouldNotifyNoPrisonerBed(victim != null))
        {
            return;
        }

        Messages.Message(
            "CannotCapture".Translate() + ": " + "NoPrisonerBed".Translate(),
            victim,
            MessageTypeDefOf.RejectInput,
            false);
    }

    /// <inheritdoc />
    public void NotifyAutoCapturedEnemies(int designatedCount)
    {
        if (!policy.ShouldNotifyAutoCapturedEnemies(designatedCount))
        {
            return;
        }

        try
        {
            Messages.Message(
                "CaptureThem_AutoCapturedEnemiesMessage".Translate(designatedCount),
                MessageTypeDefOf.NeutralEvent,
                historical: false);
        }
        catch
        {
            // Silently ignore if message queue or DefOf is uninitialized in isolated environments
        }
    }
}
