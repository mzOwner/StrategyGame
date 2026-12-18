using Strategy.Ai;
using Strategy.Ai.Plan;
using Strategy.Core.Entities;
using Strategy.Core.Sessions;
using Strategy.Core.Units;

namespace Strategy.Ai.Expert;

/// <summary>One measured blow from a hex. A score of zero is a blow the unit should not take.</summary>
internal readonly record struct Blow(int Score, bool Kills, bool EndsBattle, EntityId Target);

/// <summary>
/// What one unit sees when a module proposes an order.
/// The goal and the guard flag come from the battle picture. The blow is the best strike from the unit's current hex.
/// </summary>
internal readonly record struct PositionReading(
    EntityId? PriorityId,
    HexCoord? Goal,
    bool Guard,
    int Percent,
    int Enemies,
    Blow Here,
    IReadOnlyList<Unit>? Hostile = null)
{
    /// <summary>Reads <paramref name="unit"/> against <paramref name="picture"/> and the enemies already listed.</summary>
    public static PositionReading For(Match match, Unit unit, BattlePicture picture, IReadOnlyList<Unit> hostile)
    {
        ArgumentNullException.ThrowIfNull(hostile);
        int percent = ExchangeJudge.ChargedPercent(match, unit);
        UnitAssignment? job = picture.AssignmentFor(unit.Id);
        var reading = new PositionReading(
            picture.PriorityTargetId,
            job?.Goal,
            job?.Role == BattleRole.Guard,
            percent,
            hostile.Count,
            default,
            hostile);
        Blow here = ExchangeJudge.BestBlow(match, unit, unit.Position, percent, reading, static _ => true);
        return reading with { Here = here };
    }
}
