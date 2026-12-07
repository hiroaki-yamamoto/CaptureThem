using System.Collections.Generic;
using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Logic;
using CaptureThem.Core.Models;
using CaptureThem.Interfaces;
using Verse;
using Verse.AI;

namespace CaptureThem.Services;

/// <summary>
/// RimWorld adapter implementing <see cref="IThreatAssessmentService"/>.
/// Streams RimWorld attack targets into pure snapshots and delegates evaluation to <see cref="IThreatAssessmentPolicy"/>.
/// </summary>
public class ThreatAssessmentService : IThreatAssessmentService
{
    private readonly IThreatAssessmentPolicy policy;

    /// <summary>
    /// Initializes a new instance of the <see cref="ThreatAssessmentService"/> class.
    /// </summary>
    /// <param name="policy">Optional pure threat assessment policy override.</param>
    public ThreatAssessmentService(IThreatAssessmentPolicy? policy = null)
    {
        this.policy = policy ?? new ThreatAssessmentPolicy();
    }

    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// <b>Time Complexity:</b> O(N) where N is the number of potential attack targets in the map cache.
    /// </para>
    /// <para>
    /// <b>Space Complexity:</b> O(1) auxiliary space via lazy iterator projection.
    /// </para>
    /// </remarks>
    public bool IsDangerNear(Pawn capturer, Pawn target, float radius)
    {
        if (capturer == null || target == null || !target.Spawned || target.Map == null)
        {
            return false;
        }

        var targetSnapshot = new ThreatTargetSnapshot(
            IsSpawned: true,
            HasMap: true,
            IsFogged: target.Position.Fogged(target.Map),
            Position: new CellCoordinate(target.Position.x, target.Position.z));

        var potentialTargets = target.Map.attackTargetsCache?.GetPotentialTargetsFor(capturer);
        if (potentialTargets == null)
        {
            return false;
        }

        return policy.IsDangerNear(true, targetSnapshot, ProjectAttackers(potentialTargets, capturer), radius);
    }

    private static IEnumerable<PotentialAttackerSnapshot> ProjectAttackers(
        IEnumerable<IAttackTarget> potentialTargets,
        Pawn capturer)
    {
        foreach (var attackTarget in potentialTargets)
        {
            if (attackTarget == null)
            {
                continue;
            }

            var isThreatDisabled = attackTarget.ThreatDisabled(capturer);
            if (isThreatDisabled)
            {
                yield return new PotentialAttackerSnapshot(true, false, false, default);
                continue;
            }

            var targetThing = attackTarget.Thing;
            if (targetThing?.Map == null)
            {
                yield return new PotentialAttackerSnapshot(false, false, false, default);
                continue;
            }

            yield return new PotentialAttackerSnapshot(
                IsThreatDisabled: false,
                HasMap: true,
                IsFogged: targetThing.Position.Fogged(targetThing.Map),
                Position: new CellCoordinate(targetThing.Position.x, targetThing.Position.z));
        }
    }
}
