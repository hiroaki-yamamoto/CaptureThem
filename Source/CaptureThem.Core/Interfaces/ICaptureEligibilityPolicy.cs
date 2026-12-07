using System;
using CaptureThem.Core.Models;

namespace CaptureThem.Core.Interfaces;

/// <summary>
/// Pure domain policy evaluating capture designation and capture work eligibility rules.
/// </summary>
public interface ICaptureEligibilityPolicy
{
    /// <summary>
    /// Evaluates whether the specified cell snapshot is valid for placing a capture designation.
    /// </summary>
    /// <param name="cell">The cell snapshot to evaluate.</param>
    /// <returns>A <see cref="CaptureAcceptance"/> indicating acceptance or rejection reason key.</returns>
    CaptureAcceptance CanDesignateCell(CellDesignationSnapshot cell);

    /// <summary>
    /// Evaluates whether the specified pawn snapshot can be designated for capture.
    /// </summary>
    /// <param name="pawn">The pawn snapshot to evaluate, or <c>null</c> if the target is not a pawn.</param>
    /// <returns>A <see cref="CaptureAcceptance"/> indicating whether the pawn can be designated.</returns>
    CaptureAcceptance CanDesignatePawn(PawnDesignationSnapshot? pawn);

    /// <summary>
    /// Evaluates whether the target described by the snapshot is eligible for capture work.
    /// </summary>
    /// <param name="target">The capturer and target snapshot.</param>
    /// <returns><c>true</c> if eligible for capture work; otherwise, <c>false</c>.</returns>
    bool IsEligibleForCaptureWork(CaptureWorkEligibilitySnapshot target);

    /// <summary>
    /// Evaluates whether the target described by the snapshot is eligible for capture work,
    /// lazily evaluating reservation capability only after all cheaper eligibility conditions succeed.
    /// </summary>
    /// <param name="target">The capturer and target snapshot.</param>
    /// <param name="canCapturerReserve">
    /// Optional lazy predicate evaluating whether the capturer can reserve the target.
    /// When <c>null</c>, <see cref="CaptureWorkEligibilitySnapshot.CanCapturerReserve"/> is used instead.
    /// </param>
    /// <returns><c>true</c> if eligible for capture work; otherwise, <c>false</c>.</returns>
    bool IsEligibleForCaptureWork(CaptureWorkEligibilitySnapshot target, Func<bool>? canCapturerReserve);
}
