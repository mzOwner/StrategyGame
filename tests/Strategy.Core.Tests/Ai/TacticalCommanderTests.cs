using Strategy.Ai;
using Strategy.Ai.Command;
using Strategy.Ai.Orders;
using Strategy.Core.Buildings;
using Strategy.Core.Combat;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Ai;

public class TacticalCommanderTests
{
    [Fact]
    public void Step_AttacksAnAdjacentEnemy()
    {
        Match match = TwoUnitBattle(columns: 2, attackerColumn: 1, defenderColumn: 0, movement: 3);
        AdvanceToPlayerOneAction(match);
        Unit defender = match.FindUnit(new EntityId(1))!;
        int health = defender.Stats.Health;

        var commander = new TacticalCommander();
        Assert.Equal(AiOrderKind.Attack, commander.Choose(match, 1).Kind);
        Assert.Equal(commander.Choose(match, 1), commander.Choose(match, 1));
        Assert.True(commander.TryStep(match, 1));

        Unit? struck = match.FindUnit(defender.Id);
        Assert.True(struck is null || struck.Stats.Health < health);
    }

    [Fact]
    public void Step_MovesCloserWhenTheEnemyIsOutOfRange()
    {
        Match match = TwoUnitBattle(columns: 4, attackerColumn: 0, defenderColumn: 3, movement: 2);
        AdvanceToPlayerOneAction(match);
        HexCoord start = match.FindUnit(new EntityId(2))!.Position;
        HexCoord defender = match.FindUnit(new EntityId(1))!.Position;

        Assert.True(new TacticalCommander().TryStep(match, 1));

        HexCoord landed = match.FindUnit(new EntityId(2))!.Position;
        Assert.True(landed.DistanceTo(defender) < start.DistanceTo(defender));
    }

    [Fact]
    public void Step_HidesOnAForestWhenItCannotClose()
    {
        GameMap map = TestMaps.Row(TerrainType.Forest, TerrainType.Forest, TerrainType.Forest, TerrainType.Forest);
        Match match = TestMatches.Start(map, maxTurns: 4);
        Assert.True(match.TryPlaceUnit(TestUnits.Create(1, ownerId: 0, movement: 0), HexCoord.FromOddR(3, 0)));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(2, ownerId: 1, movement: 0, range: 1), HexCoord.FromOddR(0, 0)));
        AdvanceToPlayerOneAction(match);

        Assert.Equal(AiOrderKind.Ambush, new TacticalCommander().Choose(match, 1).Kind);
        Assert.True(new TacticalCommander().TryStep(match, 1));
        Assert.True(match.IsAmbushing(new EntityId(2)));
    }

    [Fact]
    public void Step_DestroysAnEnemySupplyWhenNoUnitCanBeStruck()
    {
        GameMap map = TestMaps.Row(TerrainType.Plain, TerrainType.Plain);
        Match match = TestMatches.Start(map, maxTurns: 4);
        Assert.True(match.TryPlaceUnit(TestUnits.Create(2, ownerId: 1, range: 1), HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(3), BuildingKind.Supply, ownerId: 0), HexCoord.FromOddR(1, 0)));
        AdvanceToPlayerOneAction(match);

        Assert.Equal(AiOrderKind.DestroyBuilding, new TacticalCommander().Choose(match, 1).Kind);
        Assert.True(new TacticalCommander().TryStep(match, 1));
        Assert.Null(match.FindBuilding(new EntityId(3)));
    }

    [Fact]
    public void Step_RefusesACounterThatWouldDestroyTheUnit()
    {
        Match match = TestMatches.Start(TestMaps.Row(TerrainType.Plain, TerrainType.Plain, TerrainType.Plain, TerrainType.Plain), maxTurns: 4);
        Assert.True(match.TryPlaceUnit(TestUnits.Create(1, health: 40, attack: 20, defense: 0, ownerId: 0), HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(2, health: 5, attack: 4, defense: 0, ownerId: 1, movement: 3), HexCoord.FromOddR(1, 0)));
        AdvanceToPlayerOneAction(match);
        HexCoord start = match.FindUnit(new EntityId(2))!.Position;
        HexCoord enemy = match.FindUnit(new EntityId(1))!.Position;

        Assert.Equal(AiOrderKind.Move, new TacticalCommander().Choose(match, 1).Kind);
        Assert.True(new TacticalCommander().TryStep(match, 1));
        Assert.True(match.FindUnit(new EntityId(2))!.Position.DistanceTo(enemy) > start.DistanceTo(enemy));
    }

    [Fact]
    public void Step_ChargesRageOnlyWhenTheBlowBecomesAKill()
    {
        Match killing = RageBattle(enemyHealth: 10, attack: 6);
        Assert.Equal(AiOrderKind.UseSkill, new TacticalCommander().Choose(killing, 1).Kind);

        Match already = RageBattle(enemyHealth: 4, attack: 8);
        Assert.Equal(AiOrderKind.Attack, new TacticalCommander().Choose(already, 1).Kind);
    }

    [Fact]
    public void Step_TakesTheHillThatTurnsTheAttackIntoAKill()
    {
        GameMap map = TestMaps.Rectangle(3, 2, (column, row) => column == 2 && row == 0 ? TerrainType.Hill : TerrainType.Plain);
        var terrain = new TerrainLibrary();
        terrain.Set(new TerrainDefinition(TerrainType.Hill, movementCost: 1, passable: true, outgoingDamage: 8));
        Match match = TestMatches.Start(map, terrain: terrain);
        Assert.True(match.TryPlaceUnit(TestUnits.Create(1, health: 8, attack: 1, defense: 0, ownerId: 0), HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(2, health: 20, attack: 5, defense: 0, ownerId: 1, movement: 3), HexCoord.FromOddR(1, 1)));
        AdvanceToPlayerOneAction(match);
        EntityId attacker = new(2);
        HexCoord hill = HexCoord.FromOddR(2, 0);
        CombatPreview here = match.GetCombatPreview(attacker);
        Assert.Equal(here, match.PreviewCombat(attacker, match.FindUnit(attacker)!.Position));
        Assert.True(match.PreviewCombat(attacker, hill).Attack > here.Attack);

        AiOrder order = new TacticalCommander().Choose(match, 1);

        Assert.Equal(AiOrderKind.Move, order.Kind);
        Assert.Equal(hill, order.Destination);
    }

    [Fact]
    public void Step_StaysOutsideATowerThatWouldDestroyTheUnit()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(8, 3), maxTurns: 4);
        Assert.True(match.TryPlaceUnit(TestUnits.Create(1, health: 40, attack: 1, ownerId: 0, movement: 1), HexCoord.FromOddR(7, 1)));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(2, health: 1, attack: 4, defense: 0, ownerId: 1, movement: 3), HexCoord.FromOddR(0, 1)));
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(3), BuildingKind.Tower, ownerId: 0), HexCoord.FromOddR(3, 1)));
        match.SetLevel(0, 1);
        AdvanceToPlayerOneAction(match);
        HexCoord start = match.FindUnit(new EntityId(2))!.Position;
        HexCoord enemy = match.FindUnit(new EntityId(1))!.Position;
        HexCoord tower = HexCoord.FromOddR(3, 1);

        Assert.True(new TacticalCommander().TryStep(match, 1));

        HexCoord landed = match.FindUnit(new EntityId(2))!.Position;
        Assert.True(landed.DistanceTo(tower) > 1);
        Assert.True(landed.DistanceTo(enemy) < start.DistanceTo(enemy));
    }

    [Fact]
    public void Step_DestroysTheLastBaseInsteadOfAChip()
    {
        GameMap map = TestMaps.Row(TerrainType.Plain, TerrainType.Plain, TerrainType.Plain);
        Match match = TestMatches.Start(map, maxTurns: 4);
        Assert.True(match.TryPlaceUnit(TestUnits.Create(1, health: 40, attack: 1, ownerId: 0), HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(2, health: 20, attack: 4, defense: 0, ownerId: 1), HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(3), BuildingKind.Base, ownerId: 0), HexCoord.FromOddR(2, 0)));
        AdvanceToPlayerOneAction(match);

        AiOrder order = new TacticalCommander().Choose(match, 1);

        Assert.Equal(AiOrderKind.DestroyBuilding, order.Kind);
        Assert.Equal(new EntityId(3), order.TargetId);
    }

    [Fact]
    public void Step_RejectsAnOwnerWhoIsNotActive()
    {
        Match match = TwoUnitBattle(columns: 2, attackerColumn: 1, defenderColumn: 0, movement: 3);
        TestMatches.Advance(match, 1);
        int health = match.FindUnit(new EntityId(1))!.Stats.Health;

        Assert.False(new TacticalCommander().TryStep(match, 1));
        Assert.Equal(health, match.FindUnit(new EntityId(1))!.Stats.Health);
    }

    [Fact]
    public void Run_PlaysTheEnemyUntilTheHumanTurn()
    {
        Match match = TwoUnitBattle(columns: 4, attackerColumn: 0, defenderColumn: 3, movement: 2);
        AdvanceToPlayerOneAction(match);

        BattleOutcome outcome = BattleSimulation.Run(match, new TacticalCommander(), new HashSet<int> { 1 }, decisionLimit: 20);

        Assert.False(outcome.Completed);
        Assert.True(outcome.Decisions > 0);
        Assert.Equal(0, outcome.ActivePlayer);
    }

    [Fact]
    public void Choose_OrdersOnlyTheSideWhoseWindowIsOpen()
    {
        Match match = TwoUnitBattle(columns: 2, attackerColumn: 1, defenderColumn: 0, movement: 3);
        TestMatches.Advance(match, 1);
        Assert.Equal(0, match.ActiveSide);
        Assert.Equal(TurnPhase.Action, match.Phase);
        var commander = new TacticalCommander();

        AiOrder order = commander.Choose(match, 0);
        Assert.Equal(new EntityId(1), order.ActorId);
        Assert.False(commander.TryStep(match, 1));
        Assert.Throws<InvalidOperationException>(() => commander.Choose(match, 1));

        Assert.True(SideOrders.TrySelect(match, commander, owner => true, out int owner, out AiOrder selected));
        Assert.Equal(0, owner);
        Assert.Equal(order, selected);
    }

    [Fact]
    public void Run_PlaysACampaignUntilTheMatchEnds()
    {
        Match match = TwoUnitBattle(columns: 2, attackerColumn: 1, defenderColumn: 0, movement: 3, maxTurns: 2);

        BattleOutcome outcome = BattleSimulation.Run(match, new TacticalCommander(), new HashSet<int> { 0, 1 }, decisionLimit: 80);

        Assert.True(outcome.Completed);
        Assert.True(match.IsComplete);
    }

    private static Match TwoUnitBattle(int columns, int attackerColumn, int defenderColumn, int movement, int maxTurns = 4)
    {
        var terrain = new TerrainType[columns];
        Array.Fill(terrain, TerrainType.Plain);
        Match match = TestMatches.Start(TestMaps.Row(terrain), maxTurns: maxTurns);
        Assert.True(match.TryPlaceUnit(TestUnits.Create(1, health: 40, attack: 4, defense: 1, ownerId: 0, movement: movement), HexCoord.FromOddR(defenderColumn, 0)));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(2, health: 20, attack: 8, defense: 0, ownerId: 1, movement: movement), HexCoord.FromOddR(attackerColumn, 0)));
        return match;
    }

    private static Match RageBattle(int enemyHealth, int attack)
    {
        Match match = TestMatches.Start(TestMaps.Row(TerrainType.Plain, TerrainType.Plain), maxTurns: 4);
        Unit caster = TestUnits.Create(2, health: 20, attack: attack, defense: 0, ownerId: 1);
        var general = new General(new EntityId(90), "Commander", ownerId: 1, mental: 40, level: 1);
        general.Learn(new Skill("edict", "Edict", SkillTarget.SingleEnemy, 0, 1, 0, effect: null, kind: SkillKind.Active));
        caster.Appoint(general);
        caster.Learn(new Skill("strike", "Strike", SkillTarget.SingleEnemy, 0, 1, 0, effect: null, kind: SkillKind.Active, attackPercent: 200));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(1, health: enemyHealth, attack: 1, defense: 0, ownerId: 0), HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(caster, HexCoord.FromOddR(1, 0)));
        AdvanceToPlayerOneAction(match);
        Assert.Equal(match.GetRageCapacity(caster.Id), match.GetRage(caster.Id));
        return match;
    }

    private static void AdvanceToPlayerOneAction(Match match)
    {
        TestMatches.Advance(match, 4);
        Assert.Equal(1, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Action, match.Phase);
    }
}
