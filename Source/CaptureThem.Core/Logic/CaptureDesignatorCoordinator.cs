using System;
using System.Collections.Generic;

namespace CaptureThem.Core.Logic;

/// <summary>
/// Pure-logic workflow coordinator for capture designation tool actions.
/// </summary>
public sealed class CaptureDesignatorCoordinator
{
    /// <summary>
    /// Designates a single thing for capture, raising a faction anger warning first when the thing is a pawn.
    /// </summary>
    /// <typeparam name="TThing">The thing reference type.</typeparam>
    /// <param name="thing">The thing being designated.</param>
    /// <param name="isPawn">Whether <paramref name="thing"/> is a pawn.</param>
    /// <param name="warnIfAngerFaction">Callback invoked when <paramref name="isPawn"/> is <c>true</c>.</param>
    /// <param name="designate">Callback applying the capture designation.</param>
    public void DesignateThing<TThing>(
        TThing thing,
        bool isPawn,
        Action<TThing> warnIfAngerFaction,
        Action<TThing> designate)
        where TThing : class
    {
        ArgumentNullException.ThrowIfNull(thing);
        ArgumentNullException.ThrowIfNull(warnIfAngerFaction);
        ArgumentNullException.ThrowIfNull(designate);

        if (isPawn)
        {
            warnIfAngerFaction(thing);
        }

        designate(thing);
    }

    /// <summary>
    /// Designates every eligible pawn present in a map cell.
    /// </summary>
    /// <typeparam name="TThing">The thing reference type.</typeparam>
    /// <param name="thingsInCell">The things located in the cell, or <c>null</c>.</param>
    /// <param name="isPawn">Predicate identifying whether a thing is a pawn.</param>
    /// <param name="canDesignate">Predicate evaluating whether a pawn can be designated.</param>
    /// <param name="designateThing">Callback designating an eligible pawn.</param>
    /// <remarks>
    /// <b>Time Complexity:</b> O(T) where T is the number of things in the cell.
    /// <b>Space Complexity:</b> O(1).
    /// </remarks>
    public void DesignateCell<TThing>(
        IReadOnlyList<TThing>? thingsInCell,
        Func<TThing, bool> isPawn,
        Func<TThing, bool> canDesignate,
        Action<TThing> designateThing)
        where TThing : class
    {
        ArgumentNullException.ThrowIfNull(isPawn);
        ArgumentNullException.ThrowIfNull(canDesignate);
        ArgumentNullException.ThrowIfNull(designateThing);

        if (thingsInCell == null)
        {
            return;
        }

        for (var i = 0; i < thingsInCell.Count; i++)
        {
            var thing = thingsInCell[i];
            if (thing != null && isPawn(thing) && canDesignate(thing))
            {
                designateThing(thing);
            }
        }
    }
}
