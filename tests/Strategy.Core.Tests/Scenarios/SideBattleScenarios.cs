using Strategy.Ai;
using Strategy.Ai.Command;
using Strategy.Ai.Orders;
using Strategy.Core.Entities;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Scenarios;

/// <summary>
/// Whole battles. The session tests check one rule. A scenario follows a fight from the opening through the side that wins.
/// </summary>
[Trait("Kind", "Scenario")]
public class SideBattleScenarios
{
    private static readonly BattleSides TwoAgainstTwo = BattleSides.Assign([0, 1, 0, 1]);

    [Fact]
    public void TwoAgainstTwo_ThePartnerKeepsTheSideAfterOnePlayerFalls()
    {
        Match match = Open();
        HexCoord victimHex = HexCoord.FromOddR(3, 2);
        HexCoord killerHex = victimHex.Neighbor(HexDirection.West);
        HexCoord partnerHex = killerHex.Neighbor(HexDirection.Northwest);
        HexCoord trailerHex = HexCoord.FromOddR(6, 2);
        HexCoord secondHex = trailerHex.Neighbor(HexDirection.West);

        Unit victim = Place(match, 1, victimHex, health: 10, attack: 1, ownerId: 0);
        Unit killer = Place(match, 2, killerHex, health: 20, attack: 40, ownerId: 1);
        Unit partner = Place(match, 3, partnerHex, health: 40, attack: 40, ownerId: 2);
        Unit second = Place(match, 4, secondHex, health: 40, attack: 40, ownerId: 2);
        Unit trailer = Place(match, 5, trailerHex, health: 10, attack: 1, ownerId: 3);

        Assert.Equal(1, victim.Position.DistanceTo(killer.Position));
        Assert.Equal(1, killer.Position.DistanceTo(partner.Position));
        Assert.Equal(1, second.Position.DistanceTo(trailer.Position));

        Assert.True(match.TryAttack(killer.Id, victim.Id, out _));

        Assert.Null(match.FindUnit(victim.Id));
        Assert.False(match.IsRouting(partner.Id));
        Assert.False(match.IsRouting(second.Id));
        Assert.Equal(40, partner.Stats.Health);
        Assert.Equal(40, second.Stats.Health);
        Assert.False(match.IsComplete);
        Assert.Null(match.Winner);
        Assert.True(SideHasLivingUnit(match, 0));
        Assert.True(SideHasLivingUnit(match, 1));

        Assert.True(match.TryAttack(partner.Id, killer.Id, out _));
        Assert.Null(match.FindUnit(killer.Id));
        Assert.NotNull(match.FindUnit(trailer.Id));
        Assert.False(match.IsComplete);

        Assert.True(match.TryAttack(second.Id, trailer.Id, out _));

        Assert.Null(match.FindUnit(trailer.Id));
        Assert.NotNull(match.FindUnit(partner.Id));
        Assert.NotNull(match.FindUnit(second.Id));
        Assert.True(match.IsComplete);
        Assert.Equal(0, match.Winner);
        Assert.Equal(0, match.GetSideFightingPower(1));
        Assert.True(match.GetSideFightingPower(0) > 0);
    }

    [Fact]
    public void Commander_PlaysATwoAgainstTwoBattleToASideResult()
    {
        Match match = Open(maxTurns: 8);
        HexCoord left = HexCoord.FromOddR(2, 2);
        HexCoord right = left.Neighbor(HexDirection.East);
        Place(match, 1, left, health: 80, attack: 40, ownerId: 0);
        Place(match, 2, right, health: 12, attack: 1, ownerId: 1);
        Place(match, 3, HexCoord.FromOddR(2, 0), health: 80, attack: 40, ownerId: 2);
        Place(match, 4, HexCoord.FromOddR(2, 0).Neighbor(HexDirection.East), health: 12, attack: 1, ownerId: 3);

        var commander = new TacticalCommander();
        var owners = new HashSet<int> { 0, 1, 2, 3 };
        var fielded = new HashSet<int>();
        bool partnerCarriedTheSide = false;
        int decisions = 0;
        while (!match.IsComplete && decisions < 200)
        {
            Assert.True(SideOrders.TrySelect(match, commander, owners.Contains, out int owner, out AiOrder order));
            Assert.Contains(owner, owners);
            AssertOrderStaysOnItsSide(match, owner, order);
            Assert.True(commander.TryApply(match, owner, order), $"{order.Kind} was rejected on turn {match.TurnNumber}.");
            decisions++;
            RememberFielded(match, fielded);
            partnerCarriedTheSide |= SideStillStandingAfterAPlayerFell(match, fielded);
        }

        Assert.True(match.IsComplete, $"The battle was still on turn {match.TurnNumber} after {decisions} orders.");
        Assert.True(partnerCarriedTheSide);
        Assert.False(SideHasLivingUnit(match, 1));
        Assert.True(SideHasLivingUnit(match, 0));
        Assert.Equal(0, match.Winner);
    }

    private static void AssertOrderStaysOnItsSide(Match match, int owner, AiOrder order)
    {
        if (order.TargetId is not EntityId target)
        {
            return;
        }

        int? targetOwner = order.Kind switch
        {
            AiOrderKind.Attack => match.FindUnit(target)?.OwnerId,
            AiOrderKind.DestroyBuilding => match.FindBuilding(target)?.OwnerId,
            AiOrderKind.UseSkill => match.FindUnit(target)?.OwnerId,
            _ => null
        };
        if (targetOwner is not int other)
        {
            return;
        }

        bool allied = match.SameSide(owner, other);
        if (order.Kind == AiOrderKind.UseSkill && order.SkillId is string skillId && order.ActorId is EntityId actor)
        {
            SkillTarget? aim = SkillAim(match, actor, skillId);
            if (aim is SkillTarget.SingleAlly or SkillTarget.Area or SkillTarget.Self)
            {
                Assert.True(allied, $"Order {order.Kind} from player {owner} aimed at player {other}.");
                return;
            }
        }

        if (order.Kind is AiOrderKind.Attack or AiOrderKind.DestroyBuilding or AiOrderKind.UseSkill)
        {
            Assert.False(allied, $"Order {order.Kind} from player {owner} aimed at player {other}.");
        }
    }

    private static SkillTarget? SkillAim(Match match, EntityId actor, string skillId)
    {
        Unit? unit = match.FindUnit(actor);
        if (unit is null)
        {
            return null;
        }

        foreach (Skill skill in unit.Skills)
        {
            if (skill.Id == skillId)
            {
                return skill.Target;
            }
        }

        return null;
    }

    private static void RememberFielded(Match match, HashSet<int> fielded)
    {
        foreach (Unit unit in match.Units)
        {
            if (unit.IsAlive)
            {
                fielded.Add(unit.OwnerId);
            }
        }
    }

    private static bool SideStillStandingAfterAPlayerFell(Match match, HashSet<int> fielded)
    {
        if (match.IsComplete)
        {
            return false;
        }

        foreach (int owner in fielded)
        {
            if (!HasLivingUnit(match, owner) && SideHasLivingUnit(match, match.Sides.SideOf(owner)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool SideHasLivingUnit(Match match, int side)
    {
        foreach (Unit unit in match.Units)
        {
            if (unit.IsAlive && match.Sides.SideOf(unit.OwnerId) == side)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasLivingUnit(Match match, int owner)
    {
        foreach (Unit unit in match.Units)
        {
            if (unit.IsAlive && unit.OwnerId == owner)
            {
                return true;
            }
        }

        return false;
    }

    private static Unit Place(Match match, int id, HexCoord position, int health, int attack, int ownerId)
    {
        Unit unit = TestUnits.Create(id, health: health, attack: attack, defense: 0, ownerId: ownerId);
        Assert.True(match.TryPlaceUnit(unit, position), $"Unit {id} did not enter {position}.");
        return unit;
    }

    private static Match Open(int maxTurns = 6)
    {
        return TestMatches.Start(TestMaps.Rectangle(8, 5), players: 4, maxTurns: maxTurns, sides: TwoAgainstTwo);
    }
}
