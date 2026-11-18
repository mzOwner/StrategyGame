namespace Strategy.Core.Effects;

/// <summary>
/// Event that activates an effect. Each effect names its own trigger.
/// An event that is not this trigger does not activate the effect and does not spend its duration.
/// </summary>
public enum ActivationTrigger
{
    /// <summary>The effect is not listening. It stays until removed or refreshed.</summary>
    None = 0,

    /// <summary>Beginning of every player's turn.</summary>
    PlayerTurnStart,

    /// <summary>End of every player's turn.</summary>
    PlayerTurnEnd,

    /// <summary>Beginning of the affected unit owner's turn.</summary>
    OwnerTurnStart,

    /// <summary>End of the affected unit owner's turn.</summary>
    OwnerTurnEnd,

    /// <summary>Beginning of a complete round, after every player has finished the previous round.</summary>
    RoundStart,

    /// <summary>End of a complete round, after the last player finishes a turn.</summary>
    RoundEnd,

    /// <summary>An attack is declared.</summary>
    Attack,

    /// <summary>The carrier receives damage.</summary>
    DamageReceived,

    /// <summary>The carrier deals damage.</summary>
    DamageDealt,

    /// <summary>An ability is activated.</summary>
    AbilityActivation
}
