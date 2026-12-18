using Strategy.Content.Json;
using Strategy.Core.Rules;

namespace Strategy.Content.Rules;

internal static class RulesLoader
{
    public static GameRules Load(string dataDirectory)
    {
        string rulesPath = Path.Combine(dataDirectory, "rules.json");
        if (!File.Exists(rulesPath))
        {
            throw new FileNotFoundException("Match rules were not found.", rulesPath);
        }

        GameRules rules = JsonFiles.Read<GameRules>(rulesPath);
        rules.Validate();
        return rules;
    }
}
