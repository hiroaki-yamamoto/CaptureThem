using CaptureThem.Core.Interfaces;
using CaptureThem.Core.Logic;
using CaptureThem.Core.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace CaptureThem.Tests;

/// <summary>
/// Unit tests for <see cref="AutoCaptureCoordinator"/>.
/// Validates hostile colony raid detection, raider incapacitation evaluation, and post-raid auto-capture orchestration.
/// </summary>
[TestClass]
public class AutoCaptureCoordinatorTests
{
    private Mock<ICaptureSettingsService> mockSettings = null!;
    private AutoCaptureCoordinator coordinator = null!;

    [TestInitialize]
    public void SetUp()
    {
        mockSettings = new Mock<ICaptureSettingsService>();
        mockSettings.Setup(s => s.AutoCaptureDownedEnemiesAfterRaid).Returns(true);
        coordinator = new AutoCaptureCoordinator(mockSettings.Object);
    }

    [TestMethod]
    public void IsRaidJobTypeName_IdentifiesVanillaAndModdedRaidJobs()
    {
        Assert.IsTrue(coordinator.IsRaidJobTypeName("LordJob_AssaultColony"));
        Assert.IsTrue(coordinator.IsRaidJobTypeName("LordJob_Siege"));
        Assert.IsTrue(coordinator.IsRaidJobTypeName("LordJob_StageThenAttack"));
        Assert.IsTrue(coordinator.IsRaidJobTypeName("LordJob_SleepThenAssaultColony"));
        Assert.IsTrue(coordinator.IsRaidJobTypeName("LordJob_BossgroupAssaultColony"));
        Assert.IsTrue(coordinator.IsRaidJobTypeName("LordJob_HateChant"));
        Assert.IsTrue(coordinator.IsRaidJobTypeName("LordJob_PsychicRitualRepeating"));
        Assert.IsTrue(coordinator.IsRaidJobTypeName("Modded_CustomAssaultColonyJob"));

        Assert.IsFalse(coordinator.IsRaidJobTypeName(null));
        Assert.IsFalse(coordinator.IsRaidJobTypeName(string.Empty));
        Assert.IsFalse(coordinator.IsRaidJobTypeName("LordJob_TradeWithColony"));
        Assert.IsFalse(coordinator.IsRaidJobTypeName("LordJob_VisitColony"));
        Assert.IsFalse(coordinator.IsRaidJobTypeName("LordJob_PsychicRitual"));
    }

    [TestMethod]
    public void IsHostileColonyRaid_ReturnsFalse_WhenLordOrPrerequisitesAreMissing()
    {
        Assert.IsFalse(coordinator.IsHostileColonyRaid(null));
        Assert.IsFalse(coordinator.IsHostileColonyRaid(new RaidLordSnapshot(false, true, true, "LordJob_AssaultColony")));
        Assert.IsFalse(coordinator.IsHostileColonyRaid(new RaidLordSnapshot(true, false, true, "LordJob_AssaultColony")));
        Assert.IsFalse(coordinator.IsHostileColonyRaid(new RaidLordSnapshot(true, true, false, "LordJob_AssaultColony")));
        Assert.IsFalse(coordinator.IsHostileColonyRaid(new RaidLordSnapshot(true, true, true, "LordJob_TradeWithColony")));
    }

    [TestMethod]
    public void IsHostileColonyRaid_ReturnsTrue_ForHostileRaidByTypeNameOrKnownFlag()
    {
        Assert.IsTrue(coordinator.IsHostileColonyRaid(new RaidLordSnapshot(true, true, true, "LordJob_AssaultColony")));
        Assert.IsTrue(coordinator.IsHostileColonyRaid(new RaidLordSnapshot(true, true, true, "CustomSubclassedRaid", IsKnownRaidJobType: true)));
    }

    [TestMethod]
    public void AreAllRaidersIncapacitated_EvaluatesOwnedPawnsAccurately()
    {
        Assert.IsFalse(coordinator.AreAllRaidersIncapacitated(null));
        Assert.IsTrue(coordinator.AreAllRaidersIncapacitated(Array.Empty<RaidPawnSnapshot>()));

        var allDownedOrDead = new[]
        {
            new RaidPawnSnapshot(IsSpawned: true, IsDowned: true, IsDead: false),
            new RaidPawnSnapshot(IsSpawned: true, IsDowned: false, IsDead: true),
            new RaidPawnSnapshot(IsSpawned: false, IsDowned: false, IsDead: false)
        };
        Assert.IsTrue(coordinator.AreAllRaidersIncapacitated(allDownedOrDead));

        var oneMobile = new[]
        {
            new RaidPawnSnapshot(IsSpawned: true, IsDowned: true, IsDead: false),
            new RaidPawnSnapshot(IsSpawned: true, IsDowned: false, IsDead: false)
        };
        Assert.IsFalse(coordinator.AreAllRaidersIncapacitated(oneMobile));
    }

    [TestMethod]
    public void AutoCaptureDownedEnemies_ReturnsZero_WhenDisabledOrMapOrPawnsMissing()
    {
        var hostileFaction = new FakeFaction("Pirates");
        var pawn = new FakePawn(hostileFaction, eligible: true);
        var designated = new List<FakePawn>();

        mockSettings.Setup(s => s.AutoCaptureDownedEnemiesAfterRaid).Returns(false);
        Assert.AreEqual(0, coordinator.AutoCaptureDownedEnemies(
            true, [pawn], hostileFaction, p => p.Faction, _ => true, p => p.Eligible, designated.Add));

        mockSettings.Setup(s => s.AutoCaptureDownedEnemiesAfterRaid).Returns(true);
        Assert.AreEqual(0, coordinator.AutoCaptureDownedEnemies(
            false, [pawn], hostileFaction, p => p.Faction, _ => true, p => p.Eligible, designated.Add));
        Assert.AreEqual(0, coordinator.AutoCaptureDownedEnemies<FakePawn, FakeFaction>(
            true, null, hostileFaction, p => p.Faction, _ => true, p => p.Eligible, designated.Add));

        Assert.AreEqual(0, designated.Count);
    }

    [TestMethod]
    public void AutoCaptureDownedEnemies_DesignatesOnlyEligibleMatchingHostilePawns_AndNotifies()
    {
        var raidFaction = new FakeFaction("Pirates");
        var otherHostileFaction = new FakeFaction("Mechs");
        var friendlyFaction = new FakeFaction("Allies");

        var eligibleRaider = new FakePawn(raidFaction, eligible: true);
        var ineligibleRaider = new FakePawn(raidFaction, eligible: false);
        var otherFactionRaider = new FakePawn(otherHostileFaction, eligible: true);
        var friendlyPawn = new FakePawn(friendlyFaction, eligible: true);
        var factionlessPawn = new FakePawn(null, eligible: true);

        var designated = new List<FakePawn>();
        var notifiedCount = 0;

        var count = coordinator.AutoCaptureDownedEnemies(
            hasMap: true,
            spawnedPawns: [eligibleRaider, ineligibleRaider, otherFactionRaider, friendlyPawn, factionlessPawn],
            raidFaction: raidFaction,
            getFaction: p => p.Faction,
            isHostileToPlayer: f => f == raidFaction || f == otherHostileFaction,
            canDesignate: p => p.Eligible,
            designate: designated.Add,
            notifyDesignated: c => notifiedCount = c);

        Assert.AreEqual(1, count);
        Assert.AreEqual(1, notifiedCount);
        CollectionAssert.AreEqual(new[] { eligibleRaider }, designated);
    }

    [TestMethod]
    public void AutoCaptureDownedEnemies_CapturesAllHostileFactions_WhenRaidFactionIsNull()
    {
        var raidFactionA = new FakeFaction("PiratesA");
        var raidFactionB = new FakeFaction("PiratesB");
        var friendlyFaction = new FakeFaction("Allies");

        var pawnA = new FakePawn(raidFactionA, eligible: true);
        var pawnB = new FakePawn(raidFactionB, eligible: true);
        var friendly = new FakePawn(friendlyFaction, eligible: true);

        var designated = new List<FakePawn>();

        var count = coordinator.AutoCaptureDownedEnemies(
            hasMap: true,
            spawnedPawns: [pawnA, pawnB, friendly],
            raidFaction: null,
            getFaction: p => p.Faction,
            isHostileToPlayer: f => f != friendlyFaction,
            canDesignate: p => p.Eligible,
            designate: designated.Add);

        Assert.AreEqual(2, count);
        CollectionAssert.AreEqual(new[] { pawnA, pawnB }, designated);
    }

    [TestMethod]
    public void AutoCaptureDownedEnemies_DoesNotNotify_WhenZeroPawnsDesignated()
    {
        var hostileFaction = new FakeFaction("Pirates");
        var ineligible = new FakePawn(hostileFaction, eligible: false);
        var notified = false;

        var count = coordinator.AutoCaptureDownedEnemies(
            hasMap: true,
            spawnedPawns: [ineligible],
            raidFaction: hostileFaction,
            getFaction: p => p.Faction,
            isHostileToPlayer: _ => true,
            canDesignate: p => p.Eligible,
            designate: _ => { },
            notifyDesignated: _ => notified = true);

        Assert.AreEqual(0, count);
        Assert.IsFalse(notified);
    }

    [TestMethod]
    public void HandleRaidFleeing_And_HandleRaidLordDestroyed_InvokeCallbackOnlyForHostileRaids()
    {
        var hostileRaid = new RaidLordSnapshot(true, true, true, "LordJob_AssaultColony");
        var friendlyVisit = new RaidLordSnapshot(true, true, false, "LordJob_VisitColony");

        var calls = 0;
        Assert.AreEqual(0, coordinator.HandleRaidFleeing(friendlyVisit, () => ++calls));
        Assert.AreEqual(0, coordinator.HandleRaidLordDestroyed(friendlyVisit, () => ++calls));
        Assert.AreEqual(0, calls);

        Assert.AreEqual(1, coordinator.HandleRaidFleeing(hostileRaid, () => ++calls));
        Assert.AreEqual(2, coordinator.HandleRaidLordDestroyed(hostileRaid, () => ++calls));
        Assert.AreEqual(2, calls);
    }

    [TestMethod]
    public void HandleRaidLordDestroyed_TriggersAutoCapture_ForHostileAnomalyCultistRaids()
    {
        var hateChantRaid = new RaidLordSnapshot(true, true, true, "LordJob_HateChant");
        var psychicRitualSiegeRaid = new RaidLordSnapshot(true, true, true, "LordJob_PsychicRitualRepeating");
        var nonHostileHateChant = new RaidLordSnapshot(true, true, false, "LordJob_HateChant");

        var calls = 0;
        Assert.AreEqual(0, coordinator.HandleRaidLordDestroyed(nonHostileHateChant, () => ++calls));
        Assert.AreEqual(1, coordinator.HandleRaidLordDestroyed(hateChantRaid, () => ++calls));
        Assert.AreEqual(2, coordinator.HandleRaidLordDestroyed(psychicRitualSiegeRaid, () => ++calls));
        Assert.AreEqual(2, calls);
    }

    [TestMethod]
    public void HandleRaidPawnDowned_TriggersOnlyWhenAllRaidersIncapacitated()
    {
        var stillActiveRaid = new RaidLordSnapshot(
            HasMap: true,
            HasFaction: true,
            IsHostileToPlayer: true,
            LordJobTypeName: "LordJob_AssaultColony",
            OwnedPawns:
            [
                new RaidPawnSnapshot(IsSpawned: true, IsDowned: true, IsDead: false),
                new RaidPawnSnapshot(IsSpawned: true, IsDowned: false, IsDead: false)
            ]);

        var defeatedRaid = stillActiveRaid with
        {
            OwnedPawns =
            [
                new RaidPawnSnapshot(IsSpawned: true, IsDowned: true, IsDead: false),
                new RaidPawnSnapshot(IsSpawned: true, IsDowned: false, IsDead: true)
            ]
        };

        var calls = 0;
        Assert.AreEqual(0, coordinator.HandleRaidPawnDowned(stillActiveRaid, () => ++calls));
        Assert.AreEqual(0, calls);

        Assert.AreEqual(1, coordinator.HandleRaidPawnDowned(defeatedRaid, () => ++calls));
        Assert.AreEqual(1, calls);
    }

    [TestMethod]
    public void HandleRaidEvents_ShortCircuitWithoutInvokingCallback_WhenAutoCaptureIsDisabled()
    {
        mockSettings.Setup(s => s.AutoCaptureDownedEnemiesAfterRaid).Returns(false);

        var defeatedRaid = new RaidLordSnapshot(
            HasMap: true,
            HasFaction: true,
            IsHostileToPlayer: true,
            LordJobTypeName: "LordJob_AssaultColony",
            OwnedPawns: [new RaidPawnSnapshot(IsSpawned: true, IsDowned: true, IsDead: false)]);

        var calls = 0;
        Assert.AreEqual(0, coordinator.HandleRaidFleeing(defeatedRaid, () => ++calls));
        Assert.AreEqual(0, coordinator.HandleRaidPawnDowned(defeatedRaid, () => ++calls));
        Assert.AreEqual(0, coordinator.HandleRaidLordDestroyed(defeatedRaid, () => ++calls));
        Assert.AreEqual(0, calls);
    }

    private sealed record FakeFaction(string Name);

    private sealed class FakePawn(FakeFaction? faction, bool eligible)
    {
        public FakeFaction? Faction { get; } = faction;
        public bool Eligible { get; } = eligible;
    }
}
