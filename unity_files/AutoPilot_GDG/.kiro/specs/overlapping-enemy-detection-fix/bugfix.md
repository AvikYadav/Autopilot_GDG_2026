# Bugfix Requirements Document

## Introduction

Each grid cell tracks enemies with a single occupancy flag (`isSomeoneOnThisCell`) and a single enemy reference (`target`). When an enemy on the detection layer enters a cell, it overwrites both. When any enemy on the detection layer leaves, both are cleared, even if other enemies are still on the cell.

Enemies leave a cell by walking out of it, by being knocked back out of it, by being destroyed, or by dying. On death the enemy plays its death animation while still on the cell, then its GameObject is deactivated. Deactivation fires the cell's trigger-exit callback (2D physics "callbacks on disable" is enabled in this project).

Reported symptom: two enemies overlap on one cell, and the Archer (`OnSightMultiLane` trigger, `throwerMultiLane` attack) kills one of them. The Archer then no longer sees the survivor standing on that same cell. It only picks the survivor up again once the survivor walks into a different cell.

The Soldier lane thrower (`OnSight`, `throwerLane`) and the Shield (`Static`) read the same occupancy flag through the row check, so the same situation makes them stop reacting to the survivor too. The Penguin slide defender (`OnPoked`, `slide`) detects enemies through its own collider and is not involved.

A related gap: while the first enemy plays its death animation it is still on the cell. If it was the last to enter, the cell hands that dying enemy to the Archer as its target even though a live enemy is on the same cell.

## Bug Analysis

### Current Behavior (Defect)

1.1 WHEN two or more enemies are on the same grid cell and one of them dies and is deactivated THEN the system clears the cell's occupancy and target, so the cell reports no enemy although the surviving enemy is still on it

1.2 WHEN two or more enemies are on the same grid cell and one of them leaves the cell by moving, being knocked back, or being destroyed THEN the system clears the cell's occupancy and target although at least one enemy is still on it

1.3 WHEN an enemy enters a grid cell that already holds one or more enemies THEN the system replaces the cell's single target reference with the newcomer and keeps no record of the enemies already there, so the exit of any one of them wipes the cell state for all of them

1.4 WHEN 1.1 or 1.2 leaves an enemy on a cell THEN the Archer does not consider that enemy a target: it stops attacking if no other cell provides a target, or attacks enemies on other cells only, until the survivor enters a different cell

1.5 WHEN 1.1 or 1.2 leaves an enemy on a cell in a defender's row and no other cell in that row is occupied THEN Soldier lane throwers in that row stop attacking and Shield defenders in that row leave their scared state, until the survivor enters a different cell

1.6 WHEN a grid cell holds at least one live enemy and an enemy in its death sequence (`IsDead()` is true, not yet deactivated), and the dying enemy was the last to enter THEN the system returns the dying enemy as the cell's target, so the Archer keeps firing at it instead of the live enemy

### Expected Behavior (Correct)

2.1 WHEN two or more enemies are on the same grid cell and one of them dies and is deactivated THEN the system SHALL keep reporting the cell as occupied, SHALL provide one of the remaining enemies as the cell's target, and SHALL NOT return the deactivated enemy

2.2 WHEN two or more enemies are on the same grid cell and one of them leaves the cell by moving, being knocked back, or being destroyed THEN the system SHALL keep reporting the cell as occupied, SHALL provide one of the remaining enemies as the cell's target, and SHALL NOT return the enemy that left

2.3 WHEN an enemy enters a grid cell that already holds one or more enemies THEN the system SHALL track every enemy on the cell individually, counting each enemy at most once, so that an enemy's exit removes only that enemy from the cell

2.4 WHEN 2.1 or 2.2 leaves an enemy on a cell THEN the Archer SHALL treat that enemy as a candidate target on its next detection update without the enemy having to enter a different cell, and SHALL retarget to it after the first enemy dies whenever its existing row-scan order selects that cell

2.5 WHEN 2.1 or 2.2 leaves an enemy on a cell in a defender's row THEN Soldier lane throwers in that row SHALL keep attacking and Shield defenders in that row SHALL stay in their scared state for as long as that enemy remains on the cell

2.6 WHEN a grid cell holds at least one live enemy and one or more enemies in their death sequence THEN the system SHALL return a live enemy as the cell's target

### Unchanged Behavior (Regression Prevention)

3.1 WHEN exactly one enemy is on a grid cell THEN the system SHALL CONTINUE TO report the cell as occupied and return that enemy as the cell's target, including while that lone enemy plays its death animation, until it is deactivated or leaves the cell

3.2 WHEN every enemy has left a grid cell (moved out, knocked back out, destroyed, or died and was deactivated) THEN the system SHALL CONTINUE TO report the cell as unoccupied and provide no target

3.3 WHEN a collider whose layer is not in the cell's `detectionLayerMask` enters or exits a grid cell THEN the system SHALL CONTINUE TO ignore it, leaving the cell's occupancy and target unchanged

3.4 WHEN a single enemy walks from one cell into the next without overlapping other enemies THEN the system SHALL CONTINUE TO show it as present on each cell it overlaps and absent from each cell it has left, at the same moments as today

3.5 WHEN the Archer runs its detection update THEN the system SHALL CONTINUE TO scan rows from 0 to the maximum row, pick the first cell that provides a target, call `SetTriggerMultiLaneAttack(true, target)` when one is found and `SetTriggerMultiLaneAttack(false, null)` when none is found

3.6 WHEN an Archer projectile is already in flight and its locked target dies THEN the system SHALL CONTINUE TO fly the projectile to the target's last known position, without redirecting it to the new target

3.7 WHEN a Soldier lane thrower or Shield runs its detection update THEN the system SHALL CONTINUE TO check only its own row (`myCell.y`) and toggle attacking or scared state on when the row is occupied and off when it is empty

3.8 WHEN the Penguin slide defender is poked or slides into enemies THEN the system SHALL CONTINUE TO trigger its attack and damage the enemies it touches exactly as today

3.9 WHEN other scripts query the grid THEN the system SHALL CONTINUE TO offer `isSomeoneInSight(int)`, `GetEnemyIfSomeoneInSight(int)`, `GetCellFromNumbering(int, int)`, `GetNearestCellNumbering(Vector3)` and `GetMaxCellCount()` with the same signatures, and grid creation, cell numbering and labels SHALL CONTINUE TO work as before

3.10 WHEN an enemy dies, spawns, or the wave-completion check runs THEN the system SHALL CONTINUE TO use the existing death sequence (death animation, then deactivation), spawn flow and active-enemy count unchanged
