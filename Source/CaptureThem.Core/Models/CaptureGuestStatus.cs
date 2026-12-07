namespace CaptureThem.Core.Models;

/// <summary>
/// Domain representation of a pawn's guest status used to evaluate post-status-change side effects.
/// </summary>
public enum CaptureGuestStatus
{
    /// <summary>
    /// Standard guest status.
    /// </summary>
    Guest = 0,

    /// <summary>
    /// Prisoner status.
    /// </summary>
    Prisoner = 1,

    /// <summary>
    /// Slave status.
    /// </summary>
    Slave = 2
}
