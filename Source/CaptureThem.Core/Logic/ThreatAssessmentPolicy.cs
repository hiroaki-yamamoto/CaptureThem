using System.Collections.Generic;
using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Models;

namespace CaptureThem.Core.Logic;

/// <summary>
/// Default pure-logic implementation of <see cref="IThreatAssessmentPolicy"/>.
/// Evaluates active threats around a target pawn respecting fog-of-war visibility and horizontal range.
/// </summary>
public sealed class ThreatAssessmentPolicy : IThreatAssessmentPolicy
{
    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// <b>Time Complexity:</b> O(N) where N is the number of potential attackers evaluated.
    /// </para>
    /// <para>
    /// <b>Space Complexity:</b> O(1) auxiliary space, enumerating in place without allocations.
    /// </para>
    /// </remarks>
    public bool IsDangerNear(
        bool hasCapturer,
        ThreatTargetSnapshot target,
        IEnumerable<PotentialAttackerSnapshot>? potentialTargets,
        float radius)
    {
        if (!hasCapturer || !target.IsSpawned || !target.HasMap || potentialTargets == null || radius < 0f)
        {
            return false;
        }

        foreach (var attacker in potentialTargets)
        {
            if (attacker.IsThreatDisabled || !attacker.HasMap)
            {
                continue;
            }

            if (!target.IsFogged && attacker.IsFogged)
            {
                continue;
            }

            if (target.Position.IsWithinHorizontalDistance(attacker.Position, radius))
            {
                return true;
            }
        }

        return false;
    }
}
