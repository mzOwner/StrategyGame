# Strategy Game

A custom 2D turn-based strategy foundation inspired by European War 5. The first milestone is a launchable MonoGame client, a rendering-free rules library, and passing unit tests. It is not a finished game.

## Layout

```text
StrategyGame.sln
src/Strategy.Hex           Pointy-top hex coordinates and layout. No rules and no rendering.
src/Strategy.Core          Pure C# match rules. No MonoGame reference and no file IO.
src/Strategy.Ai            Enemy orders for campaign simulation and battlefield auto-mode.
  Command/               Side commanders and the battle manager.
  Plan/                  The strategic engine, then one side's jobs.
  Orders/                The order a match accepts or rejects, and the one choice that picks it.
  Expert/                Strike, building, skill, move, and posture modules. ExpertOrders ranks them.
  Models/                A model seat. The offline model answers with that same choice.
src/Strategy.Content       Loads JSON units, items, skills, maps, terrain, and match rules.
  Catalog/               The catalog that hands those loaders to the rest of the game.
  Rules/ Units/ Items/ Skills/ Maps/ Terrain/ Effects/ Json/
src/Strategy.Engine        2D framework on MonoGame DesktopGL. References hex layout only.
  Graphics/ Input/ Scenes/ UI/ Animation/ Resources/ Configuration/
src/Strategy.Client        DesktopGL executable and the test battlefield.
  Battlefield/           One session: content, the match, and the tactical commander.
  Scenes/                The battlefield view and the commands a click can send.
tests/Strategy.Core.Tests  xUnit tests for the match rules.
Data/                      JSON units, items, skills, maps, and match rules.
```

`Strategy.Core` does not reference the engine, the content loader, or the commander. The engine does not reference the rules. `BattlefieldSession` is where they meet: it loads `Data/`, places the map, and seats the commanders on that match. The battlefield scene draws the session.

## Rules

Combat is deterministic. An attack runs defense, then evasion, then critical. An attacker with damage places at least one damage. A higher minimum-damage rule can raise a partial hit, and it cannot exceed the attacker's damage.

Every unit has a morale total, starting at 0. Terrain, effects, and enemy position add steps, and the total may rise past 2 or fall past -3. Stats, stun, and resistance use the total clamped to -3 through 2, so extra steps remain until something pulls the total back inside the ladder. One step changes damage, defense, accuracy, evasion, movement, critical, and mental by 2 percent of the base stats. Two steps change them by 5 percent, and three steps down change them by 8 percent. The shift rounds to the nearest point and is at least one point whenever the effect rank is not zero. A total of -3 or below stuns the unit, so it cannot move, attack, or use a skill. A total of 2 or above resists debuffs while it holds. Position steps are morale, so resistance does not ignore them. Enemies on both adjacent ends of a lane cost one step, and a second lane does not add another. A mountain is not an enemy, so it does not form that lane. Mountains and enemies together cost two steps when they fill all six adjacent hexes. A mountain costs 999 movement, so a unit cannot enter it, and movement does not check the terrain type. Hill damage and forest defense, like the other terrain curves, are taken from the base stat. A land unit on water loses 10 percent of damage, defense, accuracy, evasion, and critical. That loss is a percentage of the base stat, rounded to the nearest point, and it does not change morale. A naval unit on water uses the naval morale instead and skips the percentage. A shot is not blocked by the terrain or the units between the attacker and the target. The first unit placed for a player is that side's lead. Each player starts with one base building, and that hex is the base. Every building holds its hex, so a unit cannot enter a base, supply, wall, or tower. Every building's level is its owner's level, and a new owner is level 1. An attack can destroy any enemy building. Destroying a supply or a base gives each living unit of the attacker one morale step for two rounds. A tower or a wall does not. At the end of its owner's turn, a tower strikes every enemy within that many hexes. The shot's damage is the tower's level, reduced by the defender's defense, and it is at least one. The defender does not strike back. A shot still passes over every building. When that owner's turn ends, each of their living units recovers `healthRecoveryPercent` of that unit's maximum health, rounded to the nearest point. The sample rules restore 5 percent, and the heal stops at maximum health. When the lead is defeated, every remaining unit of that player loses one morale step for the rest of the battle and retreats to the base, out of the player's control. When every one of those units is on a hex next to the base, they leave the battle. The battle also ends when a side that fielded units has none left, or when every base that was placed has been destroyed. The turn cap is 999. A grant that should last the battle is an effect of 999 rounds, including the morale step from a fallen lead. A side with no living units loses. When the turn cap ends the battle and more than one side still has units, the side with the greater fighting power wins. A unit's power is its owner's level multiplied by its current health, range, and its damage, defense, accuracy, evasion, movement, critical, and mental, including its items. Equal power is a draw.

Rage is a separate gauge. A general's level is the capacity, and a unit with no general has none. The gauge fills when the unit enters the battle and again at each of its owner's turn starts, by <c>mental * mental / (mental + 100)</c>, and by at least one when mental is above zero. An active skill needs a full gauge. Using it resolves the general's active skill, empties the gauge, and charges the unit's active skill until the next attack or the owner's turn end. The fill uses effective mental, so a morale shift on mental changes how fast the gauge fills.

Effects carry a kind and a duration. Duration zero lasts until removed. A duration of 999 rounds lasts the battle, because the turn cap is 999. A positive duration ticks down when the effect's own event fires. The supported payloads are passive modifiers, active timed modifiers, mitigation, regeneration, and triggers. Upgrade rank scales magnitude linearly up to a cap. The effect clock advances only when a turn method is called.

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

The window opens at 1280×720. Arrow keys or WASD pan, the mouse wheel zooms, click selects a tile, Enter advances the turn phase, and Escape closes the game. The tactical commander plays every side except the human. O toggles that enemy auto-mode, and I toggles campaign auto-mode, which also plays the human side. Window settings are in `src/Strategy.Client/Config/engine.json`.

`StrategicEngine` reads one side and chooses a stance before any unit moves. Assault closes with the enemy army. Defend falls back to a friendly base when the visible enemy army is stronger and no blow is worth taking. Siege takes buildings when no enemy army is visible. `BattlePlan` then gives every unit a job: press the enemy lead, raid a nearer supply, hold the lead while an ally is closer, or screen that base. The commander breaks that job when the position has a sharper action. It takes a kill it can reach, including a wounded unit it can finish before a long march on the lead. It refuses a blow whose counter would destroy the unit. It steps onto terrain that turns the next attack into a kill, and it stays outside a tower shot that would destroy the unit. It charges a rage skill only when that charge changes the blow into a kill or a safe trade. The same position still yields the same order. `BattleManager` plays that commander through the whole turn, or through the battle when every owner is seated. A campaign seats the enemy owners and stops when the human turn begins.

The expert modules rank the legal plays. One choice reads that ranking. It keeps a kill, a rage skill, or a base. When the next line is within 250 points and steps onto a forest or a hill, it takes that step. The tactical commander plays that choice, and the offline model answers a briefing with the same choice. An external model may still answer the briefing. A missing or illegal answer falls back to the choice. Campaign auto-mode plays every owner until the match ends. The match still accepts or rejects each order.

`DebugLog` keeps a numbered transcript in memory. The battlefield writes it to `logs/battlefield.log` beside the executable when the battle opens and again after every automated run that issues an order. A rejected order is logged once and is not tried again until the phase changes. Each action records the stance and unit jobs, the order, and what the match changed.

## Not in this milestone

A full battle UI, save games, multiplayer, and real art are not implemented.
