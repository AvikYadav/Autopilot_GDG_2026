# AutoPilot

AutoPilot is a lane-based auto-battler built in Unity for a GDG event. Nobody plays it live. A team enters its Team ID, the game pulls that team's defence layout and the enemy wave from a backend, and the battle runs on its own. During the run the game can freeze and ask the team's agent (through the backend) whether to place extra defences. When the run ends, the game posts a results report.

- Unity **6000.1.17f1** (Unity 6.1), URP with the 2D Renderer
- Target platform: **WebGL**
- Backend: any HTTP JSON service. Defaults to `http://127.0.0.1:5000`
- Repo: https://github.com/GDSC-NSUT/autopilot-game-engine

## Contents

1. [Requirements](#1-requirements)
2. [Getting started](#2-getting-started)
3. [Project layout](#3-project-layout)
4. [How a run works](#4-how-a-run-works)
5. [Unity project settings](#5-unity-project-settings)
6. [Backend](#6-backend)
7. [Building for WebGL](#7-building-for-webgl)
8. [Tweaking guide](#8-tweaking-guide)
9. [Testing](#9-testing)
10. [Code conventions](#10-code-conventions)
11. [Troubleshooting](#11-troubleshooting)

---

## 1. Requirements

| Tool | Notes |
|---|---|
| Unity Hub + Unity **6000.1.17f1** | Add the **WebGL Build Support** module. Use this exact version. Opening the project in another version re-imports and upgrades assets, which creates noisy diffs. |
| Git | Required even if you downloaded a zip. Package Manager pulls `com.coffee.ui-effect` (UIEffect) from GitHub, so Git must be on `PATH` before you open the project. |
| IDE | Visual Studio 2022 or JetBrains Rider. Both IDE packages are already installed. |
| Python 3.9+ | Only for the reference backend in [6.8](#68-reference-backend-flask). |

## 2. Getting started

1. Clone the repo:
   ```bash
   git clone https://github.com/GDSC-NSUT/autopilot-game-engine.git
   ```
2. In Unity Hub: **Add > Add project from disk**, pick the cloned folder (the one with `Assets/`, `Packages/` and `ProjectSettings/`), and open it with 6000.1.17f1.
3. Wait for the first import. TextMeshPro essentials are already in `Assets/imported Assets/TextMesh Pro`, so there's nothing extra to import.
4. Choose how to run it:

   **Without a backend (fastest).** Open `Assets/Scenes/Main.unity`, select the `GameManager` object, tick **Quick Test Mode**, and press Play. The wave comes from `EnemySpawnHandler` and the layout from `DefencesPlacementSystem` in the Inspector. There are no reinforcements, no coins and no results push. Untick it again before you commit or build.

   **Full flow.** Start a backend (the [reference backend](#68-reference-backend-flask) works), make sure Quick Test Mode is off, open `Assets/Scenes/Menu.unity`, press Play, enter `TEAM01` and press Submit.

## 3. Project layout

| Path | Contents |
|---|---|
| `Assets/Scenes/` | `Menu.unity` (build index 0) and `Main.unity` (build index 1) |
| `Assets/Scripts/` | All game code, in one flat folder |
| `Assets/Prefabs/defences/`, `Assets/Prefabs/enemies/` | Unit prefabs. Unit stats live here |
| `Assets/Prefabs/ProjectileS/`, `Assets/Prefabs/particleEffects/` | Projectiles and VFX |
| `Assets/animations/` | Animator controllers and clips for each unit, plus UI animations |
| `Assets/materials/` | CRT and VHS shaders and materials, laser material |
| `Assets/StreamingAssets/intro.mp4` | Menu intro video |
| `Assets/Settings/` | URP asset and 2D renderer |
| `Assets/Tests/Editor/` | EditMode tests |
| `Assets/.kiro/` | Specs, design notes and the coding rules (`steering/codebase-rules.md`) |
| `Assets/JMO Assets/`, `Assets/VFXPACK_IMPACT_WALLCOEUR_FreeVersion/`, `Assets/imported Assets/` | Third-party art, VFX and TextMeshPro |

### Key scripts

| Script | Where it lives | Role |
|---|---|---|
| `NetworkManager` | Menu > NetworkManager (persists into Main) | Every HTTP call, backend URLs, retry settings |
| `UIController` | Menu > Controller | Team ID input, Submit, error text, debug URL fields |
| `GameManager` | Main > GameManager | Run lifecycle, win/loss, reinforcements, taunts, fast-forward, coins, results push |
| `EnemySpawningHandler` | Main > EnemySpawnHandler | Builds and spawns the wave |
| `PlacementSystem` | Main > DefencesPlacementSystem | Places defences from JSON, at the start and mid-run |
| `CustomGridSystem`, `GridCell` | Main > Grid | Builds the 11 × 6 grid and tracks which tiles hold enemies |
| `DefenceBase`, `DefenceAttack` | Defence prefabs | Defence health, targeting and attacks |
| `EnemyAI`, `EnemyAttack` | Enemy prefabs | Enemy movement, targeting and attacks |
| `Projectile` | Projectile prefabs | Straight and arcing shots |
| `LoggingSystem` (static) | none | Damage and kill logs, results report, state snapshot |
| `SpawnSettings.cs`, `GameSettings.cs`, `ReinforcementRules.cs`, `PlacementLedger.cs` | none | Pure logic for backend settings, reinforcements and unit naming |
| `LosingTrigger` | Main > LossingCond | An enemy reaching the left edge means a loss |
| `GameBoundManager` | Main | Destroys anything that leaves the play area |
| `CRTPauseController`, `VHSEffect` | Main > GameManager | CRT zoom-out and fast-forward VHS look |
| `CRTMenu` | Menu > Controller | Menu CRT and TV frame |
| `EndScreenSplatter` | Main > SplatEffect | Eggs and tomatoes on the end screen |

## 4. How a run works

```mermaid
sequenceDiagram
    participant O as Operator
    participant G as Game (WebGL)
    participant B as Backend
    O->>G: Team ID + Submit (Menu)
    G->>B: POST /api/team
    B-->>G: level JSON (layout, wave, settings, coins)
    Note over G: Main loads and the battle runs on its own
    loop Every reinforcement interval (game time)
        G->>B: POST /api/reinforcements (snapshot, game frozen)
        B-->>G: place or skip, plus new coin balance
    end
    Note over G: Win when the whole wave is defeated<br/>Loss when an enemy crosses column 0
    G->>B: POST /api/results (after 5 s on the end screen)
    Note over G: Back to the Menu
```

- The grid has 11 columns (x 0 to 10) and 6 rows (y 0 to 5). A tile is 1.5 world units. Column 0 is the base side.
- Enemies spawn at column 10 and walk left in their own row. They stop at the first defence in range and attack it.
- **Win:** every enemy has spawned and is gone. **Loss:** any enemy touches the trigger past column 0.
- **Reinforcement pause:** the CRT zooms out, time eases to 0, the snapshot is sent, and the reply is applied while frozen.
- **Taunts:** the game slows to 0.25× while a character insults the team. Each taunt fires at most once per run.
- **Fast-forward:** hold the button for 2×. Taunts and reinforcement pauses reset it to 1×, and it's ignored during a pause.
- `GameManager` tracks one phase at a time (`Running`, `InteractionEngine`, `ReinforcementPause`, `Over`), so taunts, reinforcements and the end screen never fight over `Time.timeScale`.

## 5. Unity project settings

These are already set in the repo. They're listed so you can check them, not so you change them.

| Setting | Value | Why it matters |
|---|---|---|
| Render pipeline | URP 17.1, 2D Renderer (`Assets/Settings/UniversalRP.asset`, `Renderer2D.asset`) | CRT and VHS effects use URP Volumes (Bloom, Chromatic Aberration, Film Grain) |
| Color space | Linear | |
| Active Input Handling | Both | Input System 1.14 drives the uGUI EventSystem |
| Scenes in build | 0 `Menu`, 1 `Main` | Code loads scenes by index. Keep this order |
| Tags | `defence`, `enemy` | Enemy raycasts and Penguin hits check these tags |
| Layers | 6 `Defences`, 7 `enemies` | Raycast masks, grid sensing, projectile hits, losing trigger |
| Sorting layers | Default, background, defences_enemies, TextUI, UI | Draw order |
| Physics 2D | Queries Hit Triggers on, Queries Start In Colliders on, Callbacks On Disable on | Dying enemies must fire `OnTriggerExit2D` so tiles clear |
| Player > Allow downloads over HTTP | Always allowed | Backend URLs are plain `http://` |
| Player > Run In Background | On | The run keeps going when the tab loses focus |
| Player > API Compatibility Level | .NET Standard 2.1 | |
| WebGL > Compression Format | Disabled | Any static file server can host the build, no special headers |
| WebGL > Exception Support | Full With Stacktrace | Readable errors in the browser console |
| WebGL > Template, default size | Default, 1280 × 720 | |
| WebGL > Maximum memory | 2048 MB | |

## 6. Backend

The game needs a small HTTP service. It can be written in anything. All bodies are UTF-8 JSON with `Content-Type: application/json`, except the screenshot upload. The game sends no auth headers.

### 6.1 Endpoints

| Endpoint | Called when | Needed |
|---|---|---|
| `POST /api/team` | Submit on the Menu | Yes |
| `POST /api/reinforcements` | Every reinforcement interval during a run | Yes, if reinforcements are on |
| `POST /api/results` | Once, about 5 s after the run ends | Yes |
| `POST /api/screenshot` | Just before each reinforcement freeze, only if `sendScreenshotToo` is on | Optional |
| `POST /api/state` | Wired in `NetworkManager.PushGameState`, but nothing calls it yet | No |

### 6.2 IDs

The list index in the Main scene is the ID. The names are also the `type` strings in snapshots and reports, spelling included.

| ID | `defenceId` | `enemyId` |
|---|---|---|
| 0 | Penguin, `defencePenguin` | Clown, `EnemClown` |
| 1 | Soldier, `defenceSolider` | Monk, `EnemyMonk` |
| 2 | Archer, `defenceArcher` | Wizard, `EnemyWizard` |
| 3 | Shield, `defenceShield` | Pirate, `EnemyPirate` |

### 6.3 `POST /api/team`

Request (the client blocks IDs shorter than 4 characters before sending, and sends the ID as typed, so trim it server-side):

```json
{ "teamID": "TEAM01" }
```

Success response (any 2xx), showing every supported key:

```json
{
  "sessionID": "abc123",
  "coins": 1000,
  "gameSettings": {
    "reinforcementsEnabled": true,
    "reinforcementIntervalSeconds": 10,
    "reinforcementHoldSeconds": 1,
    "sendScreenshotToo": false
  },
  "spawnSettings": {
    "interArrivalTime": 3,
    "timeDecreaseRate": 0.25,
    "minInterArrivalTime": 0.5,
    "spawnSequence": [1, 1, 0, 3]
  },
  "enemies": [
    { "enemyId": 0, "count": 4 },
    { "enemyId": 1, "count": 4, "allowedRows": [1, 2, 3] }
  ],
  "defencePlacementData": [
    { "defenceId": 3, "defenceGridPosition": { "x": 1, "y": 2 } },
    { "defenceId": 1, "defenceGridPosition": { "x": 0, "y": 2 } }
  ]
}
```

| Key | Type | If missing | Notes |
|---|---|---|---|
| `sessionID` | string | `"Not Implemented Yet"` | Echoed in every snapshot, screenshot and report |
| `coins` | int | 0 | Shown on screen. The client doesn't check costs |
| `gameSettings.reinforcementsEnabled` | bool | Inspector value (on) | |
| `gameSettings.reinforcementIntervalSeconds` | float, game seconds | Inspector value (10) | 0 or less turns reinforcements off. Fast-forward makes it arrive sooner |
| `gameSettings.reinforcementHoldSeconds` | float, real seconds | Inspector value (1) | How long the decision text stays up |
| `gameSettings.sendScreenshotToo` | bool | Inspector value (off) | Upload a JPEG before each freeze |
| `spawnSettings.interArrivalTime` | float, seconds | Inspector value (3) | Wait after the first spawn |
| `spawnSettings.timeDecreaseRate` | float, seconds | Inspector value (0.25) | Taken off the wait after each spawn |
| `spawnSettings.minInterArrivalTime` | float, seconds | Inspector value (0) | Floor for the wait |
| `spawnSettings.spawnSequence` | int[] of enemyIds | random order | Used in order. If an ID has nothing left in the queue, a random enemy spawns instead. Random once the list runs out |
| `enemies[].enemyId` | int, 0 to 3 | | |
| `enemies[].count` | int | | Wave size is the sum of all counts |
| `enemies[].allowedRows` | int[], 0 to 5 | all rows | Out-of-range rows are dropped with a warning. If none are valid, all rows are used |
| `defencePlacementData[]` | cards | no defences | `defenceId` 0 to 3, `x` 0 to 10, `y` 0 to 5 |

Partial `gameSettings` and `spawnSettings` objects are fine. Each missing field keeps its Inspector value (from `GameManager` and `EnemySpawnHandler` in Main). Each spawn also has a 0.3 s spawn flash before the enemy appears.

Error response (any non-2xx). The `error` text is shown on the Menu as-is:

```json
{ "error": "Team 'abc' not found" }
```

If the body isn't JSON, the Menu shows `Request failed (<code>): <error>`. The team request isn't retried.

### 6.4 What the backend must validate

The client trusts the data it receives.

- **IDs and tiles.** Keep IDs in 0 to 3 and tiles inside the grid. A bad defence card throws and stops every card after it. In the starting layout it also aborts the rest of setup, so reinforcements and the coin display don't start that run. A bad `enemyId` stops the wave from being built, so the run never ends.
- **Coins.** The `Cost` field on the prefabs isn't read by the client. Price defences, check budgets and send the new balance back yourself.
- **One defence per tile.** The client doesn't check. Stacked defences just overlap.
- **At least one enemy.** An empty wave counts as an instant win.
- **Results.** The report is built by the client, so treat it as untrusted.

### 6.5 `POST /api/reinforcements`

The first call comes one `reinforcementIntervalSeconds` of game time after the run starts. The timer restarts after each pause. A pause waits for any taunt to finish, and pauses stop once the wave is done or the run is over.

Request: a snapshot of the battlefield at the freeze.

```json
{
  "teamID": "TEAM01",
  "sessionID": "abc123",
  "elapsedSeconds": 30.4,
  "counts": { "activeDefenceCount": 2, "activeEnemyCount": 1, "enemiesQueued": 9, "totalEnemiesInWave": 13 },
  "defences": [
    { "id": "defenceShield_0", "type": "defenceShield", "health": 640, "maxHealth": 700, "position": { "x": 1, "y": 2 } },
    { "id": "defenceSolider_0", "type": "defenceSolider", "health": 150, "maxHealth": 150, "position": { "x": 0, "y": 2 } }
  ],
  "enemies": [
    { "id": "EnemyMonk_2", "type": "EnemyMonk", "health": 280, "maxHealth": 280, "position": { "x": 6, "y": 2 }, "isAttacking": false, "isDead": false }
  ]
}
```

- `elapsedSeconds` is game time since the run started.
- A defence `position` is its placement tile. Health at 0 or below means it's destroyed and playing its death animation.
- An enemy `position` is its nearest tile. `isAttacking` means it has stopped at a defence. `isDead` means it's playing its death animation.
- Only spawned enemies are listed. `enemiesQueued` counts the ones still waiting.
- Unit IDs are unique for the whole run: `<PrefabName>_<n>`.

Response:

```json
{
  "placeDefences": true,
  "coins": 450,
  "defencePlacementData": [
    { "defenceId": 3, "defenceGridPosition": { "x": 4, "y": 2 } }
  ]
}
```

- `"placeDefences": false`, an empty body or unreadable JSON means skip.
- `coins` is optional. Leave it out to keep the current balance. It's applied on any 2xx, including a skip.
- Cards use the start-of-run format. They're added, and nothing is removed.
- A non-2xx reply shows "No response from agent, resuming". Nothing is placed and coins don't change.

The game stays frozen for the whole request, so agent thinking time costs nothing in game. Each attempt times out after 10 s. Timeouts and connection errors are retried, 3 attempts in total, 2 s apart, so the worst-case freeze is about 34 s plus the CRT transitions. HTTP errors aren't retried.

### 6.6 `POST /api/results`

Sent once per run (not in Quick Test Mode) after 5 real seconds on the end screen. The game then waits up to 40 s for the push to finish and returns to the Menu either way. It uses the same retry rules as above.

```json
{
  "teamID": "TEAM01",
  "sessionID": "abc123",
  "success": true,
  "durationSeconds": 81.4,
  "enemiesKilled": 13,
  "defencesDestroyed": 1,
  "totalDefenceDamage": 4200.0,
  "totalEnemyDamage": 1650.0,
  "defences": [
    { "id": "defenceSolider_0", "position": { "x": 0, "y": 2 }, "damageDealt": 900.0,
      "destroyed": true, "destroyedAtTime": 42.1, "type": "defenceSolider" }
  ],
  "enemies": [
    { "id": "EnemClown_0", "damageDealt": 300.0, "killed": true, "killedAtTime": 37.9, "type": "EnemClown" }
  ],
  "defenceTypeStats": [
    { "type": "defenceSolider", "unitCount": 1, "totalDamageDealt": 900.0, "unitsDestroyed": 1 }
  ],
  "enemyTypeStats": [
    { "type": "EnemClown", "unitCount": 1, "totalDamageDealt": 300.0, "unitsKilled": 1 }
  ]
}
```

- `success` is `true` for a win and `false` for a loss.
- A unit only appears if it dealt damage or died.
- `destroyedAtTime` and `killedAtTime` are seconds since the run started. `-1` means it didn't happen.
- A defence's `position` is recorded when it deals damage. A Shield never deals damage, so a destroyed Shield reports `(0,0)`.

### 6.7 `POST /api/screenshot` (optional)

`multipart/form-data` with three parts: `screenshot` (JPEG, max 1280 px wide, quality 75), `teamID` and `sessionID`. It's taken just before the CRT freeze, only when `sendScreenshotToo` is on. The game ignores failures. The file name it sends is informational, so pick your own storage name.

### 6.8 Reference backend (Flask)

A minimal backend for local testing. It serves `TEAM01`, always skips reinforcements, and prints results. Save it as `server.py` anywhere outside `Assets/` (Unity would import it otherwise).

```python
# Minimal AutoPilot backend for local testing. No auth, no persistence.
import uuid

from flask import Flask, jsonify, request

app = Flask(__name__)

# Per-team data: starting coins + starting layout (validate these before the event)
TEAMS = {
    "TEAM01": {
        "coins": 1000,
        "defencePlacementData": [
            {"defenceId": 3, "defenceGridPosition": {"x": 1, "y": 2}},
            {"defenceId": 1, "defenceGridPosition": {"x": 0, "y": 2}},
        ],
    },
}

# Level config shared by every team (every key is optional)
LEVEL = {
    "gameSettings": {
        "reinforcementsEnabled": True,
        "reinforcementIntervalSeconds": 10,
        "reinforcementHoldSeconds": 1,
        "sendScreenshotToo": False,
    },
    "spawnSettings": {
        "interArrivalTime": 3,
        "timeDecreaseRate": 0.25,
        "minInterArrivalTime": 0.5,
    },
    "enemies": [
        {"enemyId": 0, "count": 4},
        {"enemyId": 1, "count": 4, "allowedRows": [1, 2, 3]},
        {"enemyId": 2, "count": 2},
        {"enemyId": 3, "count": 3},
    ],
}


@app.after_request
def add_cors(response):
    # WebGL runs in a browser, so calls from another origin need CORS
    response.headers["Access-Control-Allow-Origin"] = "*"
    response.headers["Access-Control-Allow-Methods"] = "POST, OPTIONS"
    response.headers["Access-Control-Allow-Headers"] = "Content-Type"
    return response


@app.post("/api/team")
def team():
    body = request.get_json(silent=True) or {}
    team_id = str(body.get("teamID", "")).strip()
    data = TEAMS.get(team_id)
    if data is None:
        # "error" is shown on the menu as-is
        return jsonify(error=f"Team '{team_id}' not found"), 404
    return jsonify(sessionID=uuid.uuid4().hex, **LEVEL, **data)


@app.post("/api/reinforcements")
def reinforcements():
    snapshot = request.get_json(silent=True) or {}
    print("SNAPSHOT", snapshot.get("teamID"), snapshot.get("elapsedSeconds"))
    # Forward the snapshot to the team's agent here. This stub always skips.
    return jsonify(placeDefences=False)


@app.post("/api/results")
def results():
    report = request.get_json(silent=True) or {}
    outcome = "win" if report.get("success") else "loss"
    print("RESULT", report.get("teamID"), report.get("sessionID"), outcome)
    return jsonify(ok=True)


@app.post("/api/screenshot")
def screenshot():
    image = request.files.get("screenshot")
    size = len(image.read()) if image else 0
    print("SCREENSHOT", request.form.get("teamID"), request.form.get("sessionID"), size, "bytes")
    return jsonify(ok=True)


if __name__ == "__main__":
    app.run(host="127.0.0.1", port=5000)
```

Run it:

```bash
python -m venv .venv
.venv\Scripts\activate          # macOS/Linux: source .venv/bin/activate
pip install flask==3.1.3
python server.py
```

Then play the Menu scene and submit `TEAM01`. Flask's built-in server is for development only. For the event, run behind a production WSGI server, restrict CORS to your game's origin, and add whatever team checks you need.

### 6.9 CORS, HTTPS and auth

- WebGL requests go through the browser. If the game page and the API are on different origins (a different host or port counts, for example a game on `localhost:8080` calling `127.0.0.1:5000`), the API must send CORS headers and answer the `OPTIONS` preflight. JSON POSTs always trigger one.
- A game page served over HTTPS can't call an `http://` API (mixed content). Serve the API over HTTPS in that case.
- There's no authentication. Anyone who knows a team ID can fetch its data or post results for it.

### 6.10 Pointing the game at a different backend

- **Permanently:** open `Menu.unity`, select `NetworkManager`, and edit the URL fields. Scene values override the defaults written in the script, so edit them in the Inspector.
- **At runtime (debug builds):** tick `DEBUG_MODE` on `NetworkManager` and enable the Menu's `DEBUG-teamDataUrl`, `DEBUG-pushResultsData` and `DEBUG-reinforcement` input fields (they're inactive in the scene). On Submit, their text replaces the team, results and reinforcement URLs. The screenshot and state URLs aren't overridden. Keep `DEBUG_MODE` off for event builds, because blank fields mean empty URLs and every request fails.
- **Retries:** `maxAttempts` (3), `retryDelaySeconds` (2) and `timeoutSeconds` (10) on the same component apply to results, reinforcements and screenshots.

## 7. Building for WebGL

1. **File > Build Profiles > Web**, then **Switch Platform**. The first switch takes a while.
2. Check the scene list: `Menu` at 0, `Main` at 1.
3. Before building, check that:
   - **Quick Test Mode** is off on Main > GameManager
   - `DEBUG_MODE` is off on Menu > NetworkManager
   - the NetworkManager URLs point at the event backend
4. **Build**, or **Build And Run** to serve it locally.
5. Host the output folder on any static server. Opening `index.html` straight from disk (`file://`) doesn't work. For a quick local check, run `python -m http.server 8080` in the build folder and open `http://localhost:8080`. Compression is disabled, so no `Content-Encoding` setup is needed.
6. Keep the `StreamingAssets` folder in the build. The intro video loads from it by URL.

## 8. Tweaking guide

Most tuning is Inspector values on prefabs or scene objects. Values saved in a scene or prefab override the defaults written in the scripts, so change them in the Inspector. Backend `gameSettings` and `spawnSettings` override the scene values at runtime.

### 8.1 Unit stats

Defences, in `Assets/Prefabs/defences/`:

| Prefab (id) | `DefenceBase` | `DefenceAttack` | Behaviour |
|---|---|---|---|
| `defencePenguin` (0) | `maxHealth` 200, `Cost` 250, trigger `OnPoked` | `slide`, `attackDamage` 500, `speed` 10 | Does nothing until hit, then slides right and hits every enemy it touches |
| `defenceSolider` (1) | 150, 200, `OnSight` | `throwerLane`, 10 per shot, `projectileSpeed` 15 | Fires along its row at enemies on or ahead of its tile |
| `defenceArcher` (2) | 100, 300, `OnSightMultiLane` | `throwerMultiLane`, 10 per arrow, `projectileSpeed` 15, `arcHeight` 1.5 | Arcing arrows at the first enemy found scanning rows from 0 upward |
| `defenceShield` (3) | 700, 150, `Static` | `None` | Blocks its row. Plays "scared" while an enemy is in the row |

Enemies, in `Assets/Prefabs/enemies/`:

| Prefab (id) | `EnemyAI` | `EnemyAttack` |
|---|---|---|
| `EnemClown` (0) | `maxHealth` 200, `movementSpeed` 2, `attackRange` 5, regen 15/s | `Thrower`, `attackDamage` 30, `projectileSpeed` 7 |
| `EnemyMonk` (1) | 280, 7, 0.75, no regen | `Melee`, 40 per strike |
| `EnemyWizard` (2) | 500, 3, 8, regen 15/s | `Lazer`, 50 per second |
| `EnemyPirate` (3) | 30, 8, 0.5, no regen | `SucideBomber`, 200 to every defence within `blastRadius` 2 |

`Enemy.prefab` is a legacy prefab and isn't mapped to any ID.

- **Attack rate** comes from the attack animation, not a field. Hits, throws, arrow releases and the Wizard's laser start all fire from animation events. To change the rate, edit the clip or the state's Speed in the unit's Animator controller under `Assets/animations/<unit>/`.
- **Regen** uses `canRegeneratehealth` and `regenerateRatePerSec` on `EnemyAI`.
- **`Cost`** isn't read by the client. Keep it in sync with your backend prices as documentation.
- **Hit flash and knockback:** `DamageVisualizer` on enemy prefabs (`colorGradient`, `isKnockbackEnabled`, `knockbackForce`, `reactionTime`).
- **Health bar colours:** `colorGradient` on `HealthBar` in `Prefabs/HealthBar.prefab`.
- **Projectile hit VFX:** `hitEffect` on the `Projectile` prefabs in `Prefabs/ProjectileS/`.

### 8.2 Adding a new defence or enemy

1. Duplicate the closest prefab in `Prefabs/defences/` or `Prefabs/enemies/` and rename it. The prefab name becomes the `type` string the backend sees.
2. Keep the root's tag (`defence` or `enemy`) and layer (`Defences` or `enemies`).
3. Give the visual child an Animator with the bools `isAttacking` and `isDead` (plus `isScared` for `Static` defences), and the relay component that forwards animation events to the root:
   - Defences use `EventParentConnectorDefence`: `DefenceThrowAnimationEvent` (lane shot), `DefenceThrowMultiLaneAnimationEvent` (arcing shot), `DestroyParentGameObject` (end of the death clip).
   - Enemies use `EventParentConnector`: `EnemyMeeleAnimationEvent`, `EnemyThrowAnimationEvent`, `EnemyLazerAnimationEvent`, `DisableGameobject` (end of the death clip).
4. Append it to `defenceIndexMapping` on Main > DefencesPlacementSystem, or `enemyAIIndexMapping` on Main > EnemySpawnHandler. The list index is the ID. Only append, because reordering changes what existing backend IDs mean.
5. Update the backend's ID checks and prices.

### 8.3 Grid

`CustomGridSystem` on Main > Grid uses `startPosLocal` (0,0) and `endPosLocal` (16,8). With a tile size of 1.5 that gives 11 × 6 tiles. The tile size is `GridCell.nodeSize`, a static in `GridCell.cs`, so changing it is a code change. The Grid object's position is tile (0,0). If you resize the grid, also move `LossingCond` (the losing trigger), the play-area bounds and the camera, and update the backend's limits. Enemies spawn in the column set by `gridColumnForEnemies` on EnemySpawnHandler (`-1` means the last column).

### 8.4 Run flow and timing

On Main > GameManager:

| Field | Value | Effect |
|---|---|---|
| `fastForwardTimeScale` | 2 | Speed while fast-forward is held |
| `sceneTransitionTime` | 5 | Real seconds on the end screen before results are pushed |
| `resultsPushMaxWait` | 40 | Max real seconds to wait for the push before going back to the Menu |
| `reinforcementsEnabled`, `reinforcementIntervalSeconds`, `reinforcementHoldSeconds`, `sendScreenshotToo` | on, 10, 1, off | Used when the backend doesn't send `gameSettings` |
| `reinforcementWaitingText` / `PlaceText` / `SkipText` / `FailedText` and matching `...Color` | | Messages on the CRT during a pause |
| `captureEnabled`, `screenshotJpgQuality`, `screenshotMaxWidth` | on, 75, 1280 | Screenshot upload (`0` width = no downscale) |
| `logStateSnapshotLocally` | on | Logs each snapshot to the Console |
| `coinText`, `coinFormat`, `coinCountTime`, `coinPopScale`, `coinGainColor`, `coinLossColor` | | Coin counter text and animation |
| `quickTestMode` | off | Run Main from Inspector data with no backend |

On Main > EnemySpawnHandler: `interArivalTime` (3, note the spelling), `timeDecreaseRate` (0.25), `minInterArrivalTime` (0), and `enemyWaves` (the Quick Test wave). The Quick Test layout is `defencePlacementData` on Main > DefencesPlacementSystem.

### 8.5 Taunts (Interaction Engine)

| What | Where |
|---|---|
| Close-call taunt: a living enemy reaches `closeCallColumn` (1), or an enemy with no defence ahead is `closeCallSeconds` (4) from the base | GameManager |
| Bad-play taunt: the share of defences lost beats the share of the wave killed by `badPlayMargin` (0.1) | GameManager |
| Slow motion: target `slowTimeScale` (0.25), one 0.1 step every `timeToSlowDown` (0.15 real seconds) | GameManager |
| Insult lines | `insultRowList` (close call) and `insultDefenceList` (bad play) in `GameManager.cs` |
| Character and clips | `interactionCharacter` and the `animations` list on GameManager. Each clip must fire `DeactivateInteractionEngineEvent` at its end, or the taunt never finishes |
| "Ha Ha HA" words | `EmoteLaugh`: words, colours, motion, timing |

### 8.6 Visual effects

| Effect | Script and asset | Main fields |
|---|---|---|
| CRT zoom-out (taunts, reinforcement pause, end screen) | `CRTPauseController` on Main > GameManager, `materials/CRTmaterial.mat` (shader `UI/CRTPauseOverlay`) | `duration` (1.2 s, also the reinforcement ease time), `ease`, `renderHeight` (540), `displayFps` (24), `bloomIntensity`, `bloomThreshold`, `chromaticAberration`, message typing (`typeCharsPerSecond`, fades, scales, `dotInterval`) |
| Menu CRT and TV frame | `CRTMenu` on Menu > Controller, `materials/CRTMenuMat.mat` (shader `UI/CRTMenu`) | The same CRT fields, plus the frame fields and `liveMaterialEdit` |
| Fast-forward VHS look | `VHSEffect` on Main > GameManager, `materials/VHSMaterial.mat` (shader `UI/VHSOverlay`) | `maxAberration`, `fadeInTime`, `fadeOutTime` |
| End-screen eggs and tomatoes | `EndScreenSplatter` on Main > SplatEffect | Spawn interval, egg chance, sizes, flight, shake, CRT glitch, sounds |
| Wobbly menu text | `GigglyText` | Vertical and horizontal `amplitude`, `speed`, `letterOffset` |
| Wizard laser | `materials/LaserEffect.mat` and the LineRenderer on `EnemyWizard` | |
| Spawn and hit VFX | `Prefabs/particleEffects/`, `spawnEffect` on EnemySpawnHandler | |
| Intro video | `Assets/StreamingAssets/intro.mp4`, `videoFileName` on `WebGLVideoPlayer` | |

## 9. Testing

- **EditMode tests** live in `Assets/Tests/Editor/` (`MidRunDefencePlacementTests`, `MidRunDefenceDetectionTests`). Run them from **Window > General > Test Runner > EditMode > Run All**. They cover the pure logic (reinforcement scheduler, response parsing, placement ledger, lane sight, retargeting) using seeded random loops. There's no asmdef, so they compile into `Assembly-CSharp-Editor`.
- **From the command line:**
  ```bash
  Unity.exe -batchmode -projectPath <path-to-project> -runTests -testPlatform EditMode -testResults results.xml
  ```
- **Manual:** use Quick Test Mode for gameplay, and the reference backend for the full loop. Useful Console lines: `Server JSON:`, `DefenceJson:` / `EnemiesJson:`, `[GameSettings]` (the settings that were applied), `[Reinforcements] request:` (each snapshot), and `Push succeeded:`. Tiles show their `(x,y)` labels in game.

## 10. Code conventions

The rules are in `Assets/.kiro/steering/codebase-rules.md`. In short:

- Make minimal changes. Don't rewrite whole files.
- Follow the naming and formatting of the file you're editing.
- Mark new code with a short comment, for example `// NEW: what it does`.
- Prefer `[SerializeField]` to `public`. Make a field public only when another script needs it, and prefer a getter for read-only access.
- Write plain, readable C#: no ternaries, no `var`, no inline `out var`, no lambdas or LINQ where a loop works, no chained assignments, and always use braces on their own lines.

## 11. Troubleshooting

| Symptom | Cause and fix |
|---|---|
| `NullReferenceException` in `GameManager.Start` when you press Play in Main | Main needs the `NetworkManager` from the Menu. Start from Menu, or turn on Quick Test Mode |
| "Enter valid team ID" | The ID is shorter than 4 characters |
| "Could not reach the server. Please check your connection." | The backend isn't running, the URL is wrong, or (in WebGL) CORS or mixed content blocked it. Check the browser console |
| Every request fails right after Submit, even with the backend up | `DEBUG_MODE` is on and the debug URL fields are empty |
| "Received invalid data from the server." | The team response isn't valid JSON |
| Main loads, nothing spawns and the run never ends | A bad `enemyId`. Look for `ArgumentOutOfRangeException` in the Console |
| Some defences missing, no reinforcements, coin counter never updates | A bad card in `defencePlacementData` (unknown ID or off-grid tile) |
| Instant win | The wave is empty (no entries, or every count is 0) |
| Reinforcement pause hangs for about 30 s | The backend is unreachable or slow. Each attempt waits 10 s, up to 3 attempts |
| Package Manager error for `com.coffee.ui-effect` | Git isn't installed or isn't on `PATH`. Install it and restart Unity Hub |
| Port 5000 already in use on macOS | AirPlay Receiver uses port 5000. Turn it off, or run the backend on another port and update the URLs |
| WebGL build is blank or the intro video is missing | Serve the build over HTTP(S) instead of `file://`, and keep the `StreamingAssets` folder |
