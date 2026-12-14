# TypeStrike

A fast-paced 2D cosmic typing shooter built in **Unity 6 (`6000.6.0f1`)** for **EC-334 Game Design & Development**. Defend your base line against descending enemy craft across six escalating sectors while applying **Boolean logic** and **De Morgan's Law** directly in combat.

---

## Gameplay & Mechanics

- **Target Lock-On & Typing:** Type the first letter of any descending enemy word to lock onto the lowest matching ship on screen. Each correct keystroke fires a laser bolt from your fighter; typos reset your combo and reduce Charge.
- **Lives & Base Defense Line:** Start with **8 Lives** (`HullTracker.MaxHull`). Crossing the bottom neon defense line damages your lives depending on the craft type.
- **Charge Meter (`0% – 100%`):**
  - Clean word kill: `+10%`
  - Allied Escort Pod docked: `+30%`
  - Typo: `-20%` | Cancel lock (`[Backspace]`): `-10%`
  - Press **`[Space]`** at **100% Charge** to unleash a **Charge Burst**, destroying lower-screen enemies.
- **Combo & Stats:** Consecutive clean words build a score multiplier up to **x5**. Live **WPM** and **Accuracy** update dynamically (the WPM timer pauses automatically between waves when no enemies are on screen).
- **Escalating Waves (Waves 1–6):** `WaveDirector` distributes spawns across three lanes and scales enemy speed (`+15%` per wave, capped at `2.5x`) and spawn cadence each sector.

---

## Controls

| Key / Input | Action |
| :--- | :--- |
| **`A – Z`** | Lock onto matching word and fire laser bolts |
| **`[Space]`** | Trigger **Charge Burst** (at 100% Charge) / Start or Restart on menus |
| **`[Enter]`** | Launch Mission (Welcome screen) / Restart Mission (Debrief screen) |
| **`[Backspace]`** | Cancel current target lock-on (`-10%` Charge) |
| **`[F1]`** | Toggle the **Boolean Shield Protocol** guide overlay |
| **`[Esc]`** | Pause / Resume the game |

---

## Craft Roster

| Craft | Base Damage | Score | Behavior |
| :--- | :---: | :---: | :--- |
| **Scout** | 1 Life | 50 | Standard fast-descending attacker |
| **Raider** | 1 Life | 60 | Agile mid-tier raider |
| **Shielded Cruiser** | 1 Life | 100 | Protected by Boolean Shield (`!S \|\| C`) |
| **Tank (Heavy)** | 2 Lives | 150 | Armored heavy craft requiring multiple hits |
| **Escort Pod (Ally)** | 0 | +50 on dock | Green ally craft — **do not shoot**; docking grants `+50` pts & `+30%` Charge (`-1` Life penalty if destroyed) |
| **Overmind Boss** | — | — | Multi-phase boss (`BossLogic`: 16 words across 2 phases with shield & generator logic) |

---

## Boolean Shield Protocol (De Morgan's Law)

Core gameplay rules are implemented as pure C# Boolean predicates in [`RuleEvaluator.cs`](Assets/Scripts/Logic/RuleEvaluator.cs):

| Rule | Original Form | Simplified Form (Runtime) | Meaning |
| :--- | :--- | :--- | :--- |
| **Cruiser Vulnerability** | `!(S && !C)` | `!S \|\| C` | Vulnerable when Shield is down (`!S`) **or** Player is at 100% Charge (`C`) |
| **Wave Spawning** | `!(F \|\| B)` | `!F && !B` | Spawns allowed when screen has `< 12` ships (`!F`) **and** no Boss is active (`!B`) |
| **Friendly Fire Check** | `!(W && A)` | `!W \|\| !A` | No penalty unless a word is completed (`W`) on an Allied Escort Pod (`A`) |
| **Boss Exposure (Phase 2)** | `!(S1 && S2)` | `!S1 \|\| !S2` | Exposed when at least one shield generator is down |
| **Boss Exposure (Phase 3)** | `!(S1 \|\| S2)` | `!S1 && !S2` | Exposed only when both shield generators are down |
| **Target Eligibility** | — | `alive && onScreen && firstLetterMatches` | Ship can be locked onto (`NotEligible = !alive \|\| !onScreen \|\| !firstLetterMatches`) |

---

## Audio, Visuals & UI

- **Audio (`AudioManager.cs`):** Looping 120 BPM retro synthwave theme with support for custom MP3 clips, plus event-driven SFX for laser hits, typos, explosions, shield deflects, base breaches, wave transitions, Victory, and Game Over.
- **Game Feel (`EffectsManager.cs` & `PlayerShip.cs`):** 60-star parallax scrolling starfield, glowing base defense barrier, smooth ship tracking rotation, neon cyan lock-on tracer, muzzle recoil, laser bolts, particle explosion bursts, and damped screen shake.
- **UI (`ScreenController.cs` & `HUDController.cs`):** Cosmic gradient Welcome screen with clickable controls, auto-hidden HUD during menus, live HUD top bar (`LIVES`, `SECTOR`, `SPEED / ACC`, `SCORE`, `COMBO`, `CHARGE`), Pause modal, `F1` Boolean Protocol overlay, and Mission Debrief screen.

---

## Architecture & Design Patterns

Pure gameplay logic is decoupled from Unity `MonoBehaviour` wrappers so core systems can be unit tested in EditMode:

- **Singleton:** `GameManager`, `ScoreTracker`, `AudioManager`, `EffectsManager`, `PoolManager`, `ScreenController`, `WaveDirector`
- **State Pattern:** `GameFlowStateMachine` (`Menu`, `Playing`, `WaveBreak`, `Paused`, `Won`, `GameOver`) and `EnemyStateMachine`
- **Observer Pattern:** Decoupled C# events (`OnLetterTyped`, `OnShipDestroyed`, `OnReachedBase`, `OnHullChanged`, `OnChargeChanged`, `OnWaveStarted`, `OnWaveCleared`, `OnGameOver`, `OnGameWon`)
- **Command Pattern:** `InputHandler` with `TypeLetterCommand`, `CancelLockCommand`, `ChargeBurstCommand`, `ShowHelpCommand`, `PauseCommand`
- **Factory Pattern:** `EnemyFactory` spawning configured craft from `EnemyData` ScriptableObjects
- **Object Pool:** `PoolManager` pooling laser bolts (`Bolt`) and enemy instances

---

## Project Structure

```text
Assets/
├── Audio/                  # Sound assets & custom victory/defeat clips
├── Data/                   # ScriptableObjects: EnemyData, MainWordBank, Wave1–Wave6
├── Prefabs/                # Ship, Bolt, and Ally Pod prefabs
├── Scenes/
│   └── SampleScene.unity   # Main playable scene
├── Scripts/
│   ├── Audio/              # AudioManager
│   ├── Core/               # GameManager, GameFlowStateMachine, HullTracker, ScoreCalculator/Tracker
│   ├── Data/               # EnemyData, WaveData, WordBank, WordPicker
│   ├── Editor/             # GameSetupHelper, ShipSpriteGenerator
│   ├── Effects/            # EffectsManager (starfield, screen shake, debris)
│   ├── Enemies/            # EnemyShip, Scout, Raider, Tank, ShieldedCruiser, EscortPod, OvermindBoss
│   ├── Infrastructure/     # PoolManager
│   ├── Input/              # TypingInput, TypingSession, InputHandler & commands
│   ├── Logic/              # RuleEvaluator (Boolean rules & De Morgan proofs)
│   ├── Player/             # PlayerShip, Bolt, ChargeMeter
│   ├── UI/                 # HUDController, ScreenController, WordDisplay, RelayAI
│   └── Waves/              # WaveDirector, EnemyFactory
├── Sprites/                # Custom ship & pod sprites
└── Tests/
    └── EditMode/           # 19 NUnit test suites covering pure C# logic & formatting
```

---

## Getting Started & Running Tests

1. **Open Project:** Open the repository folder in **Unity `6000.6.0f1`** (Unity 6) with URP 2D.
2. **Open Scene:** Load `Assets/Scenes/SampleScene.unity`.
3. **Play:** Set the Game view to **16:9 Aspect** (`1x` scale) and press **Play**.
4. **Run Unit Tests:** Open **`Window > General > Test Runner`**, select **`EditMode`**, and click **`Run All`** to run the 19 test fixtures in `Assets/Tests/EditMode/`.
5. **Build Standalone (Windows):** Open **`File > Build Profiles`**, select the **Windows** profile, verify `Assets/Scenes/SampleScene.unity` is enabled, and click **`Build`**.
