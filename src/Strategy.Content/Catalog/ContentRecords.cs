using Strategy.Core.Actions;
using Strategy.Core.Buildings;
using Strategy.Core.Effects;
using Strategy.Core.Items;
using Strategy.Core.Maps;
using Strategy.Core.Skills;
using Strategy.Core.Stats;
using Strategy.Core.Units;

namespace Strategy.Content.Catalog;

internal sealed class EffectRecord
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public EffectType? Kind { get; init; }

    public EffectType? Type { get; init; }

    public EffectTrigger Trigger { get; init; } = EffectTrigger.None;

    public ActivationTrigger? ActivationTrigger { get; init; }

    public TargetScope? TargetScope { get; init; }

    public int? ProcessingPriority { get; init; }

    public StackingPolicy? Stacking { get; init; }

    public int Magnitude { get; init; }

    public int DurationTurns { get; init; }

    public int MagnitudePerRank { get; init; }

    public int MaxRank { get; init; }

    public StatId? Stat { get; init; }

    public int? StatAmount { get; init; }

    public ModifierLayer? Layer { get; init; }

    public TerrainType? RequiresTerrain { get; init; }

    public int MoraleBonus { get; init; }
}

internal sealed class UnitRecord
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public UnitClass? Class { get; init; }

    public int? MaxHealth { get; init; }

    public int? Attack { get; init; }

    public int? Defense { get; init; }

    public int? Movement { get; init; }

    public int? MinimumRange { get; init; }

    public int? MaximumRange { get; init; }

    public int? Accuracy { get; init; }

    public int? Evasion { get; init; }

    public int? Critical { get; init; }

    public int Mental { get; init; }

    public GrowthRecord? Growth { get; init; }

    public List<string> Skills { get; init; } = [];

    public List<string> Items { get; init; } = [];

    public List<EffectRecord> Effects { get; init; } = [];
}

internal sealed class GrowthRecord
{
    public decimal? Health { get; init; }

    public decimal? Attack { get; init; }

    public decimal? Defense { get; init; }

    public decimal? Accuracy { get; init; }

    public decimal? Evasion { get; init; }

    public decimal? Critical { get; init; }
}

internal sealed class GrowthExponentRecord
{
    public decimal Health { get; init; }

    public decimal Attack { get; init; }

    public decimal Defense { get; init; }

    public decimal Accuracy { get; init; }

    public decimal Evasion { get; init; }

    public decimal Critical { get; init; }
}

internal sealed class ItemRecord
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public EquipmentSlot? Slot { get; init; }

    public int AttackBonus { get; init; }

    public int DefenseBonus { get; init; }

    public int HealthBonus { get; init; }

    public int AccuracyBonus { get; init; }

    public int EvasionBonus { get; init; }

    public int MovementBonus { get; init; }

    public int CriticalBonus { get; init; }

    public int MentalBonus { get; init; }
}

internal sealed class SkillRecord
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public SkillTarget? Target { get; init; }

    public int Power { get; init; }

    public int Range { get; init; }

    public int CooldownTurns { get; init; }

    public EffectRecord? Effect { get; init; }

    public int MovementActionCost { get; init; }

    public int AttackActionCost { get; init; }

    public int ResourceCost { get; init; }

    public bool RequiresOpenActivation { get; init; }

    public bool PreventsCounterattack { get; init; }

    public bool PreventsPassage { get; init; }

    public SkillKind Kind { get; init; } = SkillKind.Targeted;

    public int AttackPercent { get; init; } = 100;

    public List<SkillBonusRecord> Bonuses { get; init; } = [];

    public List<SkillGrantRecord> Grants { get; init; } = [];
}

internal sealed class SkillBonusRecord
{
    public StatId? Stat { get; init; }

    public int Amount { get; init; }
}

internal sealed class SkillGrantRecord
{
    public UnitActionKind? Action { get; init; }

    public int Count { get; init; } = 1;

    public bool SurvivesNormalCompletion { get; init; }

    public ActionExpiration? Expiration { get; init; }

    public bool RequiresActiveOwner { get; init; }
}

internal sealed class TerrainRecord
{
    public TerrainType? Terrain { get; init; }

    public int? MovementCost { get; init; }

    public bool? Passable { get; init; }

    public int? OutgoingDamage { get; init; }

    public int? Armor { get; init; }

    public int? StatPenaltyPercent { get; init; }

    public int? NavalMorale { get; init; }

    public int? MaxHexDistance { get; init; }

    public string? NavalPassiveId { get; init; }
}

internal sealed class TerrainFile
{
    public List<TerrainRecord> Terrains { get; init; } = [];
}

internal sealed class TileRecord
{
    public int X { get; init; }

    public int Y { get; init; }

    public TerrainType? Terrain { get; init; }

    public int? MovementCost { get; init; }
}

internal sealed class MapRecord
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public int Width { get; init; }

    public int Height { get; init; }

    public TerrainType? DefaultTerrain { get; init; }

    public int? DefaultMovementCost { get; init; }

    public List<TileRecord> Tiles { get; init; } = [];

    public List<DeploymentRecord> Deployments { get; init; } = [];

    public List<BuildingRecord> Buildings { get; init; } = [];
}

internal sealed class BuildingRecord
{
    public BuildingKind? Kind { get; init; }

    public int Owner { get; init; }

    public int X { get; init; }

    public int Y { get; init; }
}

internal sealed class DeploymentRecord
{
    public string Unit { get; init; } = string.Empty;

    public int Owner { get; init; }

    public int X { get; init; }

    public int Y { get; init; }
}
