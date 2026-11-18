namespace Strategy.Core.Actions;

/// <summary>Where an action charge came from.</summary>
public enum ActionGrantOrigin
{
    /// <summary>The one movement action and one attack action given at the owner's turn.</summary>
    NormalAllowance,

    /// <summary>Charges created by an active skill.</summary>
    Skill
}
