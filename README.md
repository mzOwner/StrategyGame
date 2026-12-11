# Strategy Game

A 2D turn-based strategy on pointy-top hexes, inspired by European War 5. The client opens on a village and can march into a test battlefield. Match rules, the village, and the commanders are plain C# with no rendering. This is a playable foundation, not a finished game.

## Run

Requirements: .NET 10 SDK. The DesktopGL runtime needs macOS 13 or newer.

```bash
dotnet build StrategyGame.sln
dotnet test StrategyGame.sln
dotnet run --project src/Strategy.Client
```

The window opens at 1280×720. Window settings are in `src/Strategy.Client/Config/engine.json`. JSON under `Data/` is copied beside the executable and loaded at startup.

## Play

The village is the home screen. Click a plot, then use the bar to raise a building, recruit a unit, hire or train a general, appoint or relieve a commander, buy or equip an item, or pass the day. The gate’s Campaign button opens the test battlefield. The village stays loaded for the session, so leaving the field keeps the home.

Escape on the village closes the game. Escape on the battlefield returns to the village.

| Input | Battlefield |
| --- | --- |
| Click a tile | Select it. A friendly unit on that tile becomes the actor. |
| Click a reachable hex | Move the selected unit. |
| Click an enemy unit or building | Attack or destroy it. |
| `1`–`9`, then click | Use that skill on the target. |
| Enter | Advance the turn phase. During the action window, Enter also ends the window. |
| `F` | Finish the selected unit’s activation. |
| `H` | Ambush from a forest. |
| Arrow keys or WASD | Pan. |
| Mouse wheel | Zoom. |
| `O` | Toggle enemy auto-mode. The tactical commander plays every side except the human. |
| `I` | Toggle campaign auto-mode. The commander also plays the human side. |

The sample rules give the action phase a 30-second window. Campaign play has no clock. An automated side does not wait one out.

## Layout

`Strategy.Hex` is coordinates and layout. `Strategy.Core` is match and village rules and references hex only. `Strategy.Content` loads JSON into those rules. `Strategy.Ai` chooses orders and references the rules only. `Strategy.Engine` is the MonoGame DesktopGL framework and references hex layout only. `Strategy.Client` is the executable. `tests/Strategy.Core.Tests` is the xUnit suite for rules, content, the village, commanders, and the client session.

`VillagePresenter` is where the village and the village picture meet. `BattlefieldSession` is where content, the match, and the tactical commander meet. The battlefield scene draws that session.

```text
StrategyGame.sln
src/Strategy.Hex            Pointy-top hex coordinates and layout.
src/Strategy.Core           Match rules, stats, combat, effects, and the village.
  Sessions/ Combat/ Stats/ Effects/ Maps/ Buildings/ Skills/ Items/ Units/
  Actions/ Experience/ Villages/ Rules/
src/Strategy.Content        JSON loaders for rules, units, items, skills, maps, terrain, and the village.
  Catalog/ Rules/ Units/ Items/ Skills/ Maps/ Terrain/ Effects/ Villages/ Json/
src/Strategy.Ai             Orders for campaign simulation and battlefield auto-mode.
  Command/                  Side commanders and the battle manager.
  Plan/                     Stance, then one side's jobs.
  Orders/                   The order a match accepts or rejects, and the choice that picks it.
  Expert/                   Strike, building, skill, move, and posture. ExpertOrders ranks them.
  Models/                   A model seat. The offline model answers with that same choice.
src/Strategy.Engine         Camera, sprites, input, scenes, UI, animation, and the village picture.
src/Strategy.Client         DesktopGL executable, the village home, and the test battlefield.
  Village/ Battlefield/ Scenes/
tests/Strategy.Core.Tests
Data/                       JSON rules, units, items, skills, maps, terrain, and the village.
```

Startup draws tiles and text from a generated white pixel. Imported art is not required.

## Rules

Combat is deterministic. An attack runs defense, then evasion, then critical. Defense at or above damage prevents the attack. Otherwise the strike is `damage * damage / (damage + defense)`. An attacker with damage places at least one point. A higher `minimumDamage` can raise a partial hit, and that floor cannot exceed the attacker’s damage. The sample rules set `minimumDamage` to 0. A shot is not blocked by the terrain, the units, or the buildings between the attacker and the target.

Terrain bonuses apply in that combat curve, from the base stat, and they shrink as the stat grows. The curve’s anchor is 100.

### Morale

Every unit starts at a morale total of 0. Terrain, effects, and enemy position add steps. The total may rise past 2 or fall past -3. Stats, stun, and resistance use the total clamped to -3 through 2, so extra steps remain until something pulls the total back inside the ladder.

One step changes damage, defense, accuracy, evasion, movement, critical, and mental by 2 percent of the base stats. Two steps change them by 5 percent, and three steps down change them by 8 percent. The shift rounds to the nearest point, and a tie moves away from zero. A rank other than zero still changes each of those stats by at least one point.

A total of -3 or below stuns the unit, so it cannot move, attack, or use a skill. A total of 2 or above resists debuffs while it holds. Position steps are morale, so resistance does not ignore them. Enemies on both adjacent ends of one lane cost one step, and a second lane does not add another. A mountain is not an enemy, so it does not form that lane. Mountains and enemies together cost two steps when they fill all six adjacent hexes, and that surround replaces the lane step.

### Terrain and movement

A mountain costs 999 movement, so a unit cannot enter it. Movement checks that cost. Hill damage and forest defense, like the other terrain curves, are taken from the base stat.

A land unit on water loses `statPenaltyPercent` of damage, defense, accuracy, evasion, and critical. The sample terrain uses 10. That loss is a percentage of the base stat, rounded to the nearest point, and it does not change morale. A naval unit on water uses the naval morale instead (2 in the sample) and skips the percentage.

### Buildings, recovery, and the end of the battle

The first unit placed for a player is that side’s lead. Each player starts with one base, and that hex is the base. Every building holds its hex, so a unit cannot enter a base, supply, wall, or tower. Every building’s level is its owner’s level, and a new owner is level 1.

An attack can destroy any enemy building. Destroying a supply or a base gives each living unit of the attacker one morale step for two rounds. A tower or a wall does not. At the end of its owner’s turn, a tower strikes every enemy within a range equal to the tower’s level. The shot’s damage is the tower’s level, reduced by the defender’s defense, and it is at least one. The defender does not strike back.

When that owner’s turn ends, each of their living units recovers `healthRecoveryPercent` of that unit’s maximum health, rounded to the nearest point. The sample rules restore 5 percent, and the heal stops at maximum health.

When the lead is defeated, every remaining unit of that player loses one morale step for the rest of the battle and retreats to the base, out of the player’s control. When every one of those units is on a hex next to the base, they leave the battle. A grant that should last the battle is an effect of 999 rounds, including that morale step. The turn cap is 999.

The battle ends when a side that fielded units has none left, when every base that was placed has been destroyed, or when the turn cap is reached. A side with no living units loses. When more than one side still has units, the side with the greater fighting power wins. A unit’s power is its owner’s level times the sum of its current health, range, and its damage, defense, accuracy, evasion, movement, critical, and mental, including its items. Equal power is a draw.

### Ambush

`H` hides a living unit that can still act and is standing on a forest. The hide lasts two rounds, including the round it starts, and entering it finishes that unit’s normal activation. A second entry does not extend the timer. The unit’s own side can see it. The hide ends when that unit attacks, when an enemy’s destination is its hex, or when the two rounds run out. Moving and using a skill leave the hide in place. An attack that breaks ambush puts one morale step on the struck unit for two round endings. A second application while that step remains is discarded.

### Rage

Rage is a separate gauge. A general’s level is the capacity, and a unit with no general has none. The gauge fills when the unit enters the battle and again at each of its owner’s turn starts, by `mental * mental / (mental + 100)`, and by at least one when mental is above zero. The fill uses effective mental, so a morale shift on mental changes how fast the gauge fills.

An active skill needs a full gauge. Using it resolves the general’s active skill, empties the gauge, and charges the unit’s active skill until the next attack or the owner’s turn end.

### Effects

Effects carry a kind and a duration. Duration zero lasts until removed. A duration of 999 rounds lasts the battle, because the turn cap is 999. A positive duration ticks down when the effect’s own event fires. The supported payloads are passive modifiers, active timed modifiers, mitigation, regeneration, and triggers. Upgrade rank scales magnitude linearly up to a cap. The effect clock advances only when a turn method is called.

### Experience

A battle records experience and does not change a level there. Pay for a kill is `enemy * enemy * enemy / (enemy + ours) / 2`, rounded to the nearest point. Combined level is the unit level plus the general level. A missing general adds zero. A peer whose unit and general are both level L pays `L * L`. An enemy of combined level zero pays nothing.

### Village

The village recruits units, produces resources, appoints and trains generals, buys stock and items, and marches a force into a battle. Infantry come from the barracks, cavalry from the stable, archers from archery, and siege weapons from the siege workshop. The farm produces food and the mine produces diamond. The command hall handles generals. The gate is the village’s hit points.

The headquarters caps every other building. It rises only when every other building is standing at its level. Each user level grants one construction point and also caps every building at that level. A building spends one construction point per level. The headquarters spends two. Buying or raising a building is paid in food. A refused command leaves the village unchanged.

Units away on campaign still count against the roster. A general away with them cannot be trained. Coming home releases the battle’s fixed stats. A unit that dies on campaign is lost. Its general stays, unassigned. Wounds come home with a survivor.

## Commanders

`StrategicEngine` reads one side and chooses a stance before any unit moves. The same position always yields the same stance.

| Stance | When |
| --- | --- |
| Assault | Close with the enemy army. A nearer supply is still a raid. |
| Defend | The visible enemy army is stronger and no blow is worth taking. Fall back to a friendly base. |
| Siege | No enemy army is visible. Take the enemy buildings. |

`BattlePlan` then gives every unit a job: press the enemy lead, raid a nearer supply, hold the lead while an ally is closer, or screen that base. The commander breaks that job when the position has a sharper action. It takes a kill it can reach, including a wounded unit it can finish before a long march on the lead. It refuses a blow whose counter would destroy the unit. It steps onto terrain that turns the next attack into a kill, and it stays outside a tower shot that would destroy the unit. It charges a rage skill only when that charge changes the blow into a kill or a safe trade.

The expert modules rank the legal plays. `StaffChoice` reads that ranking. It keeps a kill, a rage skill, or a base. When the next line is within 250 points and steps onto a forest or a hill, it takes that step. The tactical commander plays that choice, and the offline model answers a briefing with the same choice. An external model may still answer the briefing. A missing or illegal answer falls back to the choice.

`BattleManager` plays that commander through the whole turn, or through the battle when every owner is seated. A campaign seats the enemy owners and stops when the human turn begins. Campaign auto-mode plays every owner until the match ends. The match still accepts or rejects each order.

`DebugLog` keeps a numbered transcript in memory. The battlefield writes it to `logs/battlefield.log` beside the executable when the battle opens and again after every automated run that issues an order. A rejected order is logged once and is not tried again until the phase changes. Each action records the stance and unit jobs, the order, and what the match changed.

## Not in this milestone

A full battle UI, save games, multiplayer, and real art are not implemented.
