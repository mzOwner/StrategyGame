# Strategy Game

A custom 2D turn-based strategy foundation inspired by European War 5. The first milestone is a launchable MonoGame client, a rendering-free rules library, and passing unit tests. It is not a finished game.

## Layout

```text
StrategyGame.sln
src/Strategy.Hex           Pointy-top hex coordinates and layout. No rules and no rendering.
src/Strategy.Core          Pure C# match rules. No MonoGame reference and no file IO.
src/Strategy.Content       Loads JSON units, items, skills, maps, terrain, and match rules.
src/Strategy.Engine        2D framework on MonoGame DesktopGL. References hex layout only.
src/Strategy.Client        DesktopGL executable and the test battlefield.
tests/Strategy.Core.Tests  xUnit tests for the match rules.
Data/                      JSON units, items, skills, maps, and match rules.
```

`Strategy.Core` does not reference the engine or the content loader. The engine does not reference the rules. The client composes them.

## Rules

Combat is deterministic. An attack runs defense, then evasion, then critical. An attacker with damage places at least one damage. A higher minimum-damage rule can raise a partial hit, and it cannot exceed the attacker's damage.

Every unit has a morale total, starting at 0. Terrain, effects, and enemy position add steps, and the total may rise past 2 or fall past -3. Stats, stun, and resistance use the total clamped to -3 through 2, so extra steps remain until something pulls the total back inside the ladder. One step changes damage, defense, accuracy, evasion, movement, critical, and mental by 2 percent of the base stats. Two steps change them by 5 percent, and three steps down change them by 8 percent. The shift rounds to the nearest point and is at least one point whenever the effect rank is not zero. A total of -3 or below stuns the unit, so it cannot move, attack, or use a skill. A total of 2 or above resists debuffs and damage over time while it holds. Position steps are morale, so resistance does not ignore them. Enemies on both adjacent ends of a lane cost one step, and a second lane does not add another. A mountain is not an enemy, so it does not form that lane. Mountains and enemies together cost two steps when they fill all six adjacent hexes. Hill damage and forest defense, like the other terrain curves, are taken from the base stat. A land unit on water loses 10 percent of damage, defense, accuracy, evasion, and critical. That loss is a percentage of the base stat, rounded to the nearest point, and it does not change morale. A naval unit on water uses the naval morale instead and skips the percentage. A shot is not blocked by the terrain or the units between the attacker and the target. The first unit placed for a player is that side's lead. Each player starts with one base building, and that hex is the base. A base, a tower, and a supply building each hold their hex, so a unit cannot enter it. A wall lets its owner's units pass and stops an enemy. Every building's level is its owner's level, and a new owner is level 1. At the end of its owner's turn, a tower strikes every enemy within that many hexes. The shot's damage is the tower's level, reduced by the defender's defense, and it is at least one. The defender does not strike back. A shot still passes over every building. When the lead is defeated, every remaining unit of that player loses one morale step for the rest of the battle and retreats to the base, out of the player's control. When every one of those units is on a hex next to the base or on the base hex, they leave the battle.

Rage is a separate gauge. A general's level is the capacity, and a unit with no general has none. The gauge fills when the unit enters the battle and again at each of its owner's turn starts, by <c>mental * mental / (mental + 100)</c>, and by at least one when mental is above zero. An active skill needs a full gauge. Using it resolves the general's active skill, empties the gauge, and charges the unit's active skill until the next attack or the owner's turn end. The fill uses effective mental, so a morale shift on mental changes how fast the gauge fills.

Effects carry a kind and a duration. Duration zero lasts until removed. A positive duration ticks down at turn end, and damage over time still lands on the turn it expires. The supported payloads are passive modifiers, active timed modifiers, damage over time, mitigation, regeneration, and triggers. Upgrade rank scales magnitude linearly up to a cap. The effect clock advances only when a turn method is called.

Match rules, units, items, skills, and maps are JSON under `Data/`. `Strategy.Content` loads that directory into rules objects. The sample rules set `minimumDamage` to 0. An attack with damage still places one point when defense or evasion would remove the rest.

## Engine

The engine owns the camera, sprite batch, procedural debug font, animation players, scene stack, keyboard and mouse edges, texture ownership, a small UI tree, and window configuration. The test screen draws tiles and text from a generated white pixel. Startup does not need imported art.

## Run

Requirements: .NET 10 SDK and macOS 13 or newer for the DesktopGL runtime.

```bash
dotnet build StrategyGame.sln
dotnet test StrategyGame.sln
dotnet run --project src/Strategy.Client
```

The window opens at 1280×720. Arrow keys or WASD pan, the mouse wheel zooms, click selects a tile, Enter advances the turn phase, and Escape closes the game. Window settings are in `src/Strategy.Client/Config/engine.json`.

## Not in this milestone

A full battle UI, save games, AI, networking, and real art are not implemented.
