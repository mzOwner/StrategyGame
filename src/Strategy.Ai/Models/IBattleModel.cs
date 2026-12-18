namespace Strategy.Ai.Models;

/// <summary>A commander model. The text it returns is a proposed order, not a change to the match.</summary>
public interface IBattleModel
{
    /// <summary>Completes one turn from the briefing. An implementation runs on this machine or calls a host.</summary>
    string Complete(string system, string user);
}
