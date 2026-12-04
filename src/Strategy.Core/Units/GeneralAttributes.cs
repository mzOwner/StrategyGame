using Strategy.Core.Rules;

namespace Strategy.Core.Units;

/// <summary>
/// Attributes a general adds to a unit's base stats. Mental is stored on <see cref="General"/> itself.
/// Every value is an integer and cannot be negative. Zero adds nothing.
/// </summary>
public readonly record struct GeneralAttributes(
    int Health = 0,
    int Damage = 0,
    int Defense = 0,
    int Accuracy = 0,
    int Evasion = 0,
    int Movement = 0,
    int Critical = 0)
{
    /// <summary>Rejects a negative attribute. Mental is checked by <see cref="General"/>.</summary>
    public void Validate()
    {
        Require(Health, RuleLimits.MaxHealth, nameof(Health));
        Require(Damage, RuleLimits.MaxStat, nameof(Damage));
        Require(Defense, RuleLimits.MaxStat, nameof(Defense));
        Require(Accuracy, RuleLimits.MaxStat, nameof(Accuracy));
        Require(Evasion, RuleLimits.MaxStat, nameof(Evasion));
        Require(Movement, RuleLimits.MaxStat, nameof(Movement));
        Require(Critical, RuleLimits.MaxStat, nameof(Critical));
    }

    private static void Require(int value, int max, string name)
    {
        if (value < 0 || value > max)
        {
            throw new ArgumentOutOfRangeException(name, value, $"General attributes must be from 0 through {max}.");
        }
    }
}
