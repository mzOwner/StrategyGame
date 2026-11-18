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
        Require(Health, nameof(Health));
        Require(Damage, nameof(Damage));
        Require(Defense, nameof(Defense));
        Require(Accuracy, nameof(Accuracy));
        Require(Evasion, nameof(Evasion));
        Require(Movement, nameof(Movement));
        Require(Critical, nameof(Critical));
    }

    private static void Require(int value, string name)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(name, value, "General attributes cannot be negative.");
        }
    }
}
