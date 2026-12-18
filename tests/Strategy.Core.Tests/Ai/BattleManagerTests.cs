using Strategy.Ai;
using Strategy.Ai.Command;
using Strategy.Ai.Orders;
using Strategy.Ai.Plan;
using Strategy.Core.Buildings;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Ai;

public class BattleManagerTests
{
    [Fact]
    public void Look_NamesTheEnemyLeadEvenWhenAnotherEnemyIsWeaker()
    {
        Match match = Field();
        Place(match, 1, ownerId: 0, column: 0, row: 0, health: 40);
        Place(match, 3, ownerId: 0, column: 5, row: 2, health: 8);
        Place(match, 2, ownerId: 1, column: 1, row: 0);
        AdvanceToPlayerOneAction(match);

        BattlePicture picture = new BattleManager().Look(match, 1);

        Assert.Equal(new EntityId(1), picture.PriorityTargetId);
        Assert.Equal(AiOrderKind.Attack, new TacticalCommander().Choose(match, 1).Kind);
        Assert.Equal(new EntityId(1), new TacticalCommander().Choose(match, 1).TargetId);
    }

    [Fact]
    public void Step_FinishesAWoundedDecoyBeforeTheLongMarch()
    {
        Match match = Field();
        Place(match, 1, ownerId: 0, column: 0, row: 0, health: 40, attack: 1);
        Place(match, 3, ownerId: 0, column: 5, row: 2, health: 8, attack: 1);
        Place(match, 2, ownerId: 1, column: 5, row: 0, movement: 3, range: 1);
        AdvanceToPlayerOneAction(match);
        Unit attacker = match.FindUnit(new EntityId(2))!;
        HexCoord start = attacker.Position;
        HexCoord lead = match.FindUnit(new EntityId(1))!.Position;
        HexCoord decoy = match.FindUnit(new EntityId(3))!.Position;
        Assert.True(start.DistanceTo(decoy) < start.DistanceTo(lead));
        Assert.False(match.IsWithinAttackRange(attacker.Id, decoy));
        Assert.False(match.IsWithinAttackRange(attacker.Id, lead));

        Assert.True(new TacticalCommander().TryStep(match, 1));

        HexCoord landed = match.FindUnit(attacker.Id)!.Position;
        Assert.True(landed.DistanceTo(decoy) < start.DistanceTo(decoy));
        Assert.True(match.IsWithinAttackRange(attacker.Id, decoy));
    }

    [Fact]
    public void Step_IgnoresADecoyThatWouldKillTheAttacker()
    {
        Match match = Field();
        Place(match, 1, ownerId: 0, column: 0, row: 0, health: 40, attack: 1);
        Place(match, 3, ownerId: 0, column: 5, row: 2, health: 40, attack: 30);
        Place(match, 2, ownerId: 1, column: 5, row: 0, movement: 3, range: 1);
        AdvanceToPlayerOneAction(match);
        Unit attacker = match.FindUnit(new EntityId(2))!;
        HexCoord start = attacker.Position;
        HexCoord lead = match.FindUnit(new EntityId(1))!.Position;
        HexCoord decoy = match.FindUnit(new EntityId(3))!.Position;
        Assert.True(start.DistanceTo(decoy) < start.DistanceTo(lead));

        Assert.True(new TacticalCommander().TryStep(match, 1));

        HexCoord landed = match.FindUnit(attacker.Id)!.Position;
        Assert.True(landed.DistanceTo(lead) < start.DistanceTo(lead));
        Assert.True(landed.DistanceTo(decoy) >= start.DistanceTo(decoy));
    }

    [Fact]
    public void PlayTurn_HoldsTheLeadWhileAnAllyCloses()
    {
        Match match = Field();
        Place(match, 1, ownerId: 0, column: 5, row: 0, health: 40, attack: 1);
        Place(match, 2, ownerId: 1, column: 0, row: 0, movement: 3, range: 1);
        Place(match, 4, ownerId: 1, column: 2, row: 0, movement: 3, range: 1);
        AdvanceToPlayerOneAction(match);
        HexCoord lead = match.FindUnit(new EntityId(2))!.Position;

        int decisions = new BattleManager().PlayTurn(match, 1, decisionLimit: 20).Decisions;

        Assert.True(decisions > 1);
        Assert.Equal(lead, match.FindUnit(new EntityId(2))!.Position);
        Assert.NotEqual(HexCoord.FromOddR(2, 0), match.FindUnit(new EntityId(4))!.Position);
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    [Fact]
    public void Step_RaidsASupplyThatIsCloserThanTheEnemy()
    {
        Match match = Field();
        Place(match, 1, ownerId: 0, column: 0, row: 4, health: 40);
        Place(match, 2, ownerId: 1, column: 7, row: 2, movement: 0, range: 0);
        Place(match, 4, ownerId: 1, column: 0, row: 0, movement: 2, range: 1);
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(5), BuildingKind.Supply, ownerId: 0), HexCoord.FromOddR(3, 0)));
        AdvanceToPlayerOneAction(match);
        Unit raider = match.FindUnit(new EntityId(4))!;
        HexCoord start = raider.Position;
        HexCoord supply = HexCoord.FromOddR(3, 0);
        HexCoord enemy = match.FindUnit(new EntityId(1))!.Position;
        Assert.True(start.DistanceTo(supply) < start.DistanceTo(enemy));

        UnitAssignment? job = new BattleManager().Look(match, 1).AssignmentFor(raider.Id);
        Assert.Equal(BattleRole.Raid, job?.Role);
        Assert.True(new TacticalCommander().TryStep(match, 1));

        HexCoord landed = match.FindUnit(raider.Id)!.Position;
        Assert.True(landed.DistanceTo(supply) < start.DistanceTo(supply));
        Assert.True(landed.DistanceTo(enemy) >= start.DistanceTo(enemy));
    }

    [Fact]
    public void Look_DefendsTheBaseWhenTheArmyIsOutmatched()
    {
        Match match = Field();
        Place(match, 1, ownerId: 0, column: 7, row: 2, health: 80, attack: 12, movement: 2);
        Place(match, 2, ownerId: 1, column: 3, row: 2, health: 10, attack: 2, movement: 2);
        HexCoord home = HexCoord.FromOddR(1, 2);
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(8), BuildingKind.Base, ownerId: 1), home));
        AdvanceToPlayerOneAction(match);
        HexCoord start = match.FindUnit(new EntityId(2))!.Position;

        BattlePicture picture = new BattleManager().Look(match, 1);

        Assert.Equal(BattleDoctrine.Defend, picture.Doctrine);
        Assert.Equal(BattleRole.Screen, picture.AssignmentFor(new EntityId(2))?.Role);
        Assert.Equal(home, picture.AssignmentFor(new EntityId(2))?.Goal);
        Assert.True(new TacticalCommander().TryStep(match, 1));
        Assert.True(match.FindUnit(new EntityId(2))!.Position.DistanceTo(home) < start.DistanceTo(home));
    }

    [Fact]
    public void Look_AssaultsWhenTheOutmatchedUnitCanAlreadyStrike()
    {
        Match match = Field();
        Place(match, 1, ownerId: 0, column: 4, row: 2, health: 80, attack: 4);
        Place(match, 2, ownerId: 1, column: 3, row: 2, health: 20, attack: 8);
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(8), BuildingKind.Base, ownerId: 1), HexCoord.FromOddR(0, 2)));
        AdvanceToPlayerOneAction(match);

        BattlePicture picture = new BattleManager().Look(match, 1);

        Assert.Equal(BattleDoctrine.Assault, picture.Doctrine);
        Assert.Equal(AiOrderKind.Attack, new TacticalCommander().Choose(match, 1).Kind);
    }

    [Fact]
    public void Look_SiegesWhenNoEnemyIsVisible()
    {
        Match match = Field();
        Place(match, 2, ownerId: 1, column: 0, row: 0);
        AdvanceToPlayerOneAction(match);

        Assert.Equal(BattleDoctrine.Siege, new BattleManager().Look(match, 1).Doctrine);
    }

    private static Match Field()
    {
        return TestMatches.Start(TestMaps.Rectangle(8, 5), maxTurns: 4);
    }

    private static void Place(Match match, int id, int ownerId, int column, int row, int health = 20, int movement = 3, int range = 1, int attack = 8)
    {
        Assert.True(match.TryPlaceUnit(
            TestUnits.Create(id, health: health, attack: attack, defense: 0, ownerId: ownerId, movement: movement, range: range),
            HexCoord.FromOddR(column, row)));
    }

    private static void AdvanceToPlayerOneAction(Match match)
    {
        TestMatches.Advance(match, 4);
        Assert.Equal(1, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Action, match.Phase);
    }
}
