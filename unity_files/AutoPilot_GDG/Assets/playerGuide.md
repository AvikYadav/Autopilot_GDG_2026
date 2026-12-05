# AutoPilot Player Guide

## How a run works

1. Enter your team ID (at least 4 characters) on the menu and submit it.
2. The game loads your starting defences and your enemy wave from the server. The battle starts right away.
3. Defences fight on their own. You can't move or command units during a run.
4. If the level has reinforcements, the game freezes every so often and the agent can add defences.
5. The run ends in a win or a loss. Results are sent automatically, and the game returns to the menu about 5 seconds later.

## The grid

```
 y
 5 ║ .  .  .  .  .  .  .  .  .  .  .  ◄
 4 ║ .  .  .  .  .  .  .  .  .  .  .  ◄
 3 ║ .  .  .  .  .  .  .  .  .  .  .  ◄  enemies enter at x = 10
 2 ║ .  .  .  .  .  .  .  .  .  .  .  ◄  and walk left
 1 ║ .  .  .  .  .  .  .  .  .  .  .  ◄
 0 ║ .  .  .  .  .  .  .  .  .  .  .  ◄
   ╚═══════════════════════════════════
 x   0  1  2  3  4  5  6  7  8  9  10
   ▲
   lose line: an enemy crossing here ends the run
```

- 11 columns (x = 0 to 10) and 6 rows (y = 0 to 5). Each tile shows its (x,y) label in game.
- x counts columns from your base (left) toward the enemy side (right). y counts rows from the bottom.
- Enemies enter at column 10. Column 0 is your last line.
- Each row is a separate lane. Enemies never change rows or turn around.
- "In front of" a unit means a higher column (toward the enemies). "Behind" means a lower column (toward your base).
- One tile is 1.5 units, and tile (x,y) is centred at (1.5x, 1.5y). Ranges and speeds below are in units unless they say tiles.

## Placing defences

Each card names a defence and a tile:

```json
{"defencePlacementData":[
  {"defenceId":3,"defenceGridPosition":{"x":1,"y":0}},
  {"defenceId":1,"defenceGridPosition":{"x":0,"y":0}}
]}
```

- Valid values: `defenceId` 0 to 3, `x` 0 to 10, `y` 0 to 5.
- One bad card (unknown ID or a tile outside the grid) stops every card after it from being placed. In the starting layout it also switches off reinforcements for that run.
- Use one defence per tile. The game doesn't check this, so stacked defences just overlap.
- Defences never move (except a triggered Penguin) and stay until destroyed.
- Each defence costs coins (see the Defences table), and the total must stay within your balance. Your balance is shown on screen.

## Enemy waves

- Enemies spawn one at a time at column 10. A spawn flash appears on the tile 0.3 s before each one.
- Row and order are random unless the level sets them. A level can limit an enemy type to certain rows or fix the spawn order.
- The gap between spawns shrinks as the wave goes on. By default it starts at 3 s and drops by 0.25 s per spawn, so long waves end with enemies arriving almost back to back. Levels can change these timings.

## Combat rules

- Units only fight in their own row. Exceptions: Archers shoot into any row, and the Pirate's blast hits nearby tiles, including the rows above and below.
- An enemy stops at the first defence it meets in its row (once it's in range) and attacks it until it's destroyed, then walks on.
- Enemies don't block each other, so several can attack one defence at once.
- Enemy projectiles and beams hit the first defence in their path. Your shots and arrows pass through your own defences and only hit enemies.
- Only Archers can hit an enemy that has got behind a defence.
- Attack rates come from attack animations, so DPS values are approximate.

## Winning and losing

- **Win:** every enemy in the wave has spawned and been defeated.
- **Lose:** any single enemy crosses the left edge of column 0, even if you still have defences.
- Losing all your defences doesn't end the run by itself, but nothing will stop the next enemy. There's no time limit.

## Reinforcements

If the level enables them:

- At a fixed interval (set by the level, 10 game seconds by default) the game freezes and sends a battlefield snapshot to the agent. The first check comes one interval after the start, and the timer restarts after each check.
- The battle stays frozen while the agent decides, so thinking time costs nothing in game.
- The reply must arrive within 10 s. A timed-out or unreachable request is retried, up to 3 attempts in total. If all attempts fail, or the server returns an error, the game resumes with nothing placed.
- The screen shows the outcome: "Agent chose to place defences", "Agent chose to skip", or "No response from agent, resuming". New defences appear before the game resumes.
- The interval counts game time, so fast-forward brings checks sooner. A check waits for any taunt to finish, and checks stop once the run ends.

### What the agent receives

```json
{
  "teamID": "TEAM01",
  "sessionID": "abc123",
  "elapsedSeconds": 30.4,
  "counts": {"activeDefenceCount": 1, "activeEnemyCount": 1, "enemiesQueued": 12, "totalEnemiesInWave": 21},
  "defences": [
    {"id": "defenceSolider_0", "type": "defenceSolider", "health": 120, "maxHealth": 150, "position": {"x": 0, "y": 2}}
  ],
  "enemies": [
    {"id": "EnemyMonk_2", "type": "EnemyMonk", "health": 280, "maxHealth": 280, "position": {"x": 6, "y": 2}, "isAttacking": false, "isDead": false}
  ]
}
```

- An enemy's `position` is the nearest tile.
- `isAttacking`: the enemy has stopped at a defence and is fighting it.
- `isDead`: the enemy is already defeated and is playing its death animation.
- A defence at 0 health or less is already destroyed and about to disappear.
- `enemiesQueued` counts enemies that haven't spawned yet.
- `type` names come from the game's unit files, spelling included. They're listed in the unit tables below.
- If the level enables it, a screenshot is also uploaded just before the freeze.

### What the agent sends back

```json
{"placeDefences": true, "coins": 450, "defencePlacementData": [
  {"defenceId": 3, "defenceGridPosition": {"x": 4, "y": 2}}
]}
```

- `"placeDefences": false`, or an empty reply, means skip.
- Cards follow the placement rules above. They're added to the field, and nothing is removed.
- `coins` (optional): your balance after this decision. Leave it out to keep the current balance.
- To stop an enemy, place the new defence between it and your base (a lower column than the enemy). An enemy that's already past a tile ignores whatever you put there.

## Screen and controls

- **Fast-forward:** hold the fast-forward button to play at 2× speed, and release it to return to normal. Taunts and reinforcement checks reset the game to normal speed, so press it again afterwards. It doesn't work during a check.
- **Coins:** your balance is shown on screen and updates after each reinforcement check.
- **Taunts:** the game slows to quarter speed while a character insults you. It's a warning, not a pause, and each kind plays at most once per run:
  - one when an enemy is about to break through (it reaches column 1, or it has a clear path and is about 4 s from your base)
  - one when you're losing defences faster than you're defeating the wave

## Results

When the run ends, the game reports win or loss, run time, enemies defeated, defences lost, and total damage dealt by each side, with per-unit and per-type breakdowns. How these become a score is decided by the event.

## Defences

| Defence | `defenceId` | Snapshot `type` | Cost | Health | Damage | Attack rate | DPS | Reach |
|---|---|---|---|---|---|---|---|---|
| Penguin | 0 | `defencePenguin` | 250 | 200 | 500 per enemy | Once | Burst | Its row, in front |
| Soldier | 1 | `defenceSolider` | 200 | 150 | 10 per shot | Every 0.25 s | ~40 | Its row, in front |
| Archer | 2 | `defenceArcher` | 300 | 100 | 10 per arrow | Every 0.38 s | ~26 | Any row |
| Shield | 3 | `defenceShield` | 150 | 700 | 0 | — | 0 | Blocks its row |

- **Penguin:** does nothing until it takes any damage, even a hit that would destroy it. Then it slides forward along its row at 10 units/s (~6.7 tiles/s), deals 500 to every enemy it touches, and leaves the field. One use only.
- **Soldier:** fires while an enemy is in its row, on its own tile or in front of it. It ignores enemies behind it. Shots travel forward at 15 units/s and hit the first enemy in their path.
- **Archer:** fires arcing arrows that track their target. It picks the lowest row with an enemy (row 0 first), then the enemy closest to your base in that row. All Archers share this rule, so they focus one target. Enemies only attack their own row, so an Archer in a quiet row is hard to reach.
- **Shield:** deals no damage. Enemies stop to attack it, and enemy projectiles and beams hit it first, so a Shield in front protects the units behind it.

## Enemies

| Enemy | `enemyId` | Snapshot `type` | Health | Speed (units/s) | Cross time* | Range | Damage | Attack rate | DPS |
|---|---|---|---|---|---|---|---|---|---|
| Clown | 0 | `EnemClown` | 200 (+15/s regen) | 2 | ~7.5 s | 5 units (~3.3 tiles) | 30 per throw | Every 1.77 s | ~17 |
| Monk | 1 | `EnemyMonk` | 280 | 7 | ~2.1 s | Melee (0.75 units) | 40 per strike | Every 1.1 s | ~36 |
| Wizard | 2 | `EnemyWizard` | 500 (+15/s regen) | 3 | ~5 s | 8 units (~5.3 tiles) | 50 per second | Continuous, after ~1.75 s wind-up | 50 |
| Pirate | 3 | `EnemyPirate` | 30 | 8 | ~1.9 s | Melee (0.5 units) | 200 blast, 2-unit radius | Once, on death | — |

\*Column 10 to column 0 without stopping.

- **Clown:** stops ~3 tiles from the first defence in its row and throws projectiles (7 units/s) straight along the row. It regenerates when hurt, so slow damage may never finish it.
- **Monk:** rushes down its row and strikes the first defence it reaches.
- **Wizard:** stops ~5 tiles from the first defence in its row, winds up, then beams it until it's destroyed. If the next defence is already in range, the beam switches to it with no new wind-up. It regenerates like the Clown.
- **Pirate:** explodes as soon as it reaches the first defence in its row, dealing 200 to every defence within 2 units (~1.3 tiles). Killing it early still sets off the blast where it falls, which hits nothing if it's away from your defences.
