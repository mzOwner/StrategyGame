namespace Strategy.Core.Villages;

/// <summary>The outcome of one village command. A refusal leaves the village unchanged.</summary>
public readonly record struct VillageResult(VillageRefusal Refusal)
{
    /// <summary>True when the command was applied.</summary>
    public bool Accepted => Refusal == VillageRefusal.None;

    /// <summary>The command was applied.</summary>
    public static VillageResult Ok { get; } = new(VillageRefusal.None);

    /// <summary>The command was refused. <paramref name="refusal"/> cannot be <see cref="VillageRefusal.None"/>.</summary>
    public static VillageResult Refuse(VillageRefusal refusal)
    {
        if (refusal == VillageRefusal.None)
        {
            throw new ArgumentOutOfRangeException(nameof(refusal), refusal, "A refusal names the rule that failed.");
        }

        return new VillageResult(refusal);
    }
}
