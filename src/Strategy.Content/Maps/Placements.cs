using Strategy.Core.Buildings;

namespace Strategy.Content.Maps;

/// <summary>One unit placed when a map battle starts. The type id comes from content, not from the client.</summary>
public readonly record struct UnitDeployment(string UnitTypeId, int OwnerId, HexCoord Position);

/// <summary>One building placed when a map battle starts.</summary>
public readonly record struct BuildingPlacement(BuildingKind Kind, int OwnerId, HexCoord Position);
