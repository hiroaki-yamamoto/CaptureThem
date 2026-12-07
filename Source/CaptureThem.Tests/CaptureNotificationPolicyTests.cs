using CaptureThem.Core.Logic;
using CaptureThem.Core.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CaptureThem.Tests;

/// <summary>
/// Unit tests for <see cref="CaptureNotificationPolicy"/>.
/// Validates faction anger warning criteria and no-bed notification guards.
/// </summary>
[TestClass]
public class CaptureNotificationPolicyTests
{
    private readonly CaptureNotificationPolicy policy = new();

    private static FactionWarningSnapshot CreateWarnableVictim() => new(
        HasFaction: true,
        IsPlayerFaction: false,
        IsFactionHidden: false,
        IsHostileToPlayer: false,
        IsPrisonerOfColony: false,
        IsHumanlike: true);

    [TestMethod]
    public void ShouldWarnFactionAnger_ReturnsTrue_ForNonHostileVisibleForeignHumanlike()
    {
        Assert.IsTrue(policy.ShouldWarnFactionAnger(CreateWarnableVictim()));
    }

    [TestMethod]
    public void ShouldWarnFactionAnger_ReturnsFalse_WhenNullOrAnyExclusionApplies()
    {
        Assert.IsFalse(policy.ShouldWarnFactionAnger(null));
        Assert.IsFalse(policy.ShouldWarnFactionAnger(CreateWarnableVictim() with { HasFaction = false }));
        Assert.IsFalse(policy.ShouldWarnFactionAnger(CreateWarnableVictim() with { IsPlayerFaction = true }));
        Assert.IsFalse(policy.ShouldWarnFactionAnger(CreateWarnableVictim() with { IsFactionHidden = true }));
        Assert.IsFalse(policy.ShouldWarnFactionAnger(CreateWarnableVictim() with { IsHostileToPlayer = true }));
        Assert.IsFalse(policy.ShouldWarnFactionAnger(CreateWarnableVictim() with { IsPrisonerOfColony = true }));
        Assert.IsFalse(policy.ShouldWarnFactionAnger(CreateWarnableVictim() with { IsHumanlike = false }));
    }

    [TestMethod]
    public void ShouldNotifyNoPrisonerBed_ReflectsVictimPresence()
    {
        Assert.IsFalse(policy.ShouldNotifyNoPrisonerBed(false));
        Assert.IsTrue(policy.ShouldNotifyNoPrisonerBed(true));
    }

    [TestMethod]
    public void ShouldNotifyAutoCapturedEnemies_ReturnsTrueOnlyWhenCountIsPositive()
    {
        Assert.IsFalse(policy.ShouldNotifyAutoCapturedEnemies(-1));
        Assert.IsFalse(policy.ShouldNotifyAutoCapturedEnemies(0));
        Assert.IsTrue(policy.ShouldNotifyAutoCapturedEnemies(1));
        Assert.IsTrue(policy.ShouldNotifyAutoCapturedEnemies(5));
    }
}
