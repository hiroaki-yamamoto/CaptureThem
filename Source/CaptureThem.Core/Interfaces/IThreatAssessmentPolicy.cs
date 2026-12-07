using System.Collections.Generic;
using CaptureThem.Core.Models;

namespace CaptureThem.Core.Interfaces;

/// <summary>
/// Pure domain policy for assessing proximate threats around a capture target.
/// </summary>
public interface IThreatAssessmentPolicy
{
    /// <summary>
    /// Determines whether any active, visible hostile attacker is within the specified horizontal radius of the target.
    /// </summary>
    /// <param name="hasCapturer">Whether a valid capturer pawn is present.</param>
    /// <param name="target">Snapshot of the target pawn.</param>
    /// <param name="potentialTargets">Sequence of potential attackers to inspect.</param>
    /// <param name="radius">Horizontal danger detection radius in map cells.</param>
    /// <returns><c>true</c> if a qualifying threat is detected within <paramref name="radius"/>; otherwise, <c>false</c>.</returns>
    bool IsDangerNear(
        bool hasCapturer,
        ThreatTargetSnapshot target,
        IEnumerable<PotentialAttackerSnapshot>? potentialTargets,
        float radius);
}
