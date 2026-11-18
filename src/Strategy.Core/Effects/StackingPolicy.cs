namespace Strategy.Core.Effects;

/// <summary>What happens when an effect id is applied to a unit that already has it.</summary>
public enum StackingPolicy
{
    /// <summary>Keep every instance. Magnitudes add together while they are active.</summary>
    Stack = 0,

    /// <summary>Keep one instance and restore its remaining activations to the definition duration.</summary>
    Refresh,

    /// <summary>Keep the existing instance and discard the new application.</summary>
    Ignore,

    /// <summary>Remove the existing instances and apply the new definition.</summary>
    Replace
}
