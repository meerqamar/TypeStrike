# TypeStrike

[![Release](https://img.shields.io/badge/Download-v1.0.0%20(Windows%20x64)-00b4d8.svg)](https://github.com/meerqamar/TypeStrike/releases/tag/v1.0.0)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Unity](https://img.shields.io/badge/Unity-6000.6.0f1-black.svg)](https://unity.com/)
[![Tests](https://img.shields.io/badge/EditMode%20Tests-20%20Suites-brightgreen.svg)](Assets/Tests/EditMode)

A fast-paced 2D cosmic typing shooter built in **Unity 6 (`6000.6.0f1`)** for **EC-334 Game Design & Development**. Defend station **Halo-9** against descending alien craft across six escalating waves while applying **Boolean logic** and **De Morgan's Law** directly in combat.

> **Quick Navigation:** [Gameplay](#gameplay--mechanics) · [Controls](#controls) · [Craft Roster](#craft-roster) · [Boolean Shield Protocol](#boolean-shield-protocol-de-morgans-law) · [Architecture](#architecture--design-patterns) · [Getting Started](#getting-started--running-tests) · [Contributing](#contributing)

---

## Gameplay & Mechanics

- **Target Lock-On & Typing:** Type the first letter of any descending enemy word to lock onto the lowest matching ship on screen. Each correct keystroke fires a laser bolt from your fighter; typos reset your combo and reduce Charge.
- **Lives / Hull Defense Line:** Start with **8 Lives** (`HullTracker.MaxHull = 8`), displayed as 8 glowing HUD segments. Enemies crossing the bottom defense barrier reduce Lives based on ship class.
- **Charge Meter (`0% – 100%`):**
  - Clean word kill: `+10%`
  - Allied Escort Pod docked: `+30%`
  - Typo: `-20%` | Cancel lock (`[Backspace]`): `-10%`
  - Press **`[Space]`** at **100% Charge** to unleash a **Charge Burst**, destroying lower-screen enemies.
- **Combo & Active WPM:** Consecutive clean words build a score multiplier up to **x5**. Live **WPM** measures active typing time only — pausing cleanly between words, spawn gaps, Escort Pod dockings, and Charge Bursts.
- **Progressive 6-Wave Campaign:** `WaveDirector` spreads spawns cleanly across **5 wide lanes** with realistic progressive speed and enemy escalation:
  - **Wave 1:** Scouts (short words, typing warm-up)
  - **Wave 2:** Scouts & Raiders
  - **Wave 3:** Raiders, Heavy Tanks & Allied Green Escort Pods
  - **Wave 4:** Raiders & Shielded Cruisers (introduces Shield Protocol Rule 1)
  - **Wave 5:** All ship classes mixed
  - **Wave 6:** **Overmind Boss** (16 words across 2 phases with between-phase Scout reinforcements)

---

## Controls

| Key / Input | Action |
| :--- | :--- |
| **`A – Z`** | Lock onto matching word and fire laser bolts |
| **`[Space]`** | Trigger **Charge Burst** (at 100% Charge) / Start or Restart on menus |
| **`[Enter]`** | Play (Home screen) / Play Again (Result screen) |
| **`[Backspace]`** | Cancel current target lock-on (`-10%` Charge) |
| **`[F1]`** | Toggle **How to Play & Shield Protocol** overlay |
| **`[Esc]`** | Pause / Resume the game |

---

## Craft Roster

| Sprite | Craft | Base Damage | Score | Behavior |
| :---: | :--- | :---: | :---: | :--- |
| <img src="Assets/Sprites/PlayerShip.png" width="44" alt="Lexon Player Ship" /> | **Lexon (Player)** | — | — | Fixed bottom interceptor; rotates toward locked target, fires plasma bolts & Charge Bursts |
| <img src="Assets/Sprites/ScoutShip.png" width="44" alt="Scout Ship" /> | **Scout** | 1 Life | 50 | Fast, short word (`3–4` letters), unshielded |
| <img src="Assets/Sprites/RaiderShip.png" width="44" alt="Raider Ship" /> | **Raider** | 1 Life | 60 | Mid-tier attacker (`5–6` letters) |
| <img src="Assets/Sprites/TankShip.png" width="44" alt="Heavy Tank" /> | **Tank (Heavy)** | 2 Lives | 150 | Armored heavy craft (`8–10` letters) |
| <img src="Assets/Sprites/CruiserShip.png" width="44" alt="Shielded Cruiser" /> | **Shielded Cruiser** | 1 Life | 100 | Cycles glowing energy shield (`3.0s UP / 1.5s DOWN`) with live `LOCKED` / `EXPOSED` badge (`!S \|\| C`) |
| <img src="Assets/Sprites/EscortPod.png" width="44" alt="Escort Pod Ally" /> | **Escort Pod (Ally)** | 0 | +50 on dock | Bright **green** word — **do not shoot**; docking grants `+50` pts & `+30%` Charge (`-1` Life if destroyed) |
| — | **Overmind Boss** | 8 Lives | +500/phase | Wave 6 flagship: 16 words across 2 phases (Phase 1: `!S \|\| C`, Phase 2: Dual Generators `!S1 \|\| !S2` + Scout wave) |

---

## Boolean Shield Protocol (De Morgan's Law)

Core gameplay rules are implemented as pure C# Boolean predicates in [`RuleEvaluator.cs`](Assets/Scripts/Logic/RuleEvaluator.cs):

| Rule | Original Form | Simplified Form (Runtime) | Meaning |
| :--- | :--- | :--- | :--- |
| **Cruiser Vulnerability** | `!(S && !C)` | `!S \|\| C` | Vulnerable when Shield is down (`!S`) **or** Player is at 100% Charge (`C`) |
| **Wave Spawning** | `!(F \|\| B)` | `!F && !B` | Spawns allowed when screen has `< 12` ships (`!F`) **and** no Boss is active (`!B`) |
| **Friendly Fire Check** | `!(W && A)` | `!W \|\| !A` | No penalty unless a word is completed (`W`) on an Allied Escort Pod (`A`) |
| **Boss Exposure (Phase 2)** | `!(S1 && S2)` | `!S1 \|\| !S2` | Exposed when at least one shield generator is down |
| **Boss Exposure (Phase 3)** | `!(S1 \|\| S2)` | `!S1 && !S2` | Exposed only when both shield generators are down (stretch rule) |
| **Target Eligibility** | — | `alive && onScreen && firstLetterMatches` | Ship can be locked onto (`NotEligible = !alive \|\| !onScreen \|\| !firstLetterMatches`) |

---

## Audio, Visuals, Settings & Profile

- **Google Sign-In & Personal Best (`GoogleAuthManager.cs`):** Desktop OAuth 2.0 + PKCE sign-in flow showing the signed-in Pilot Name and persistent per-account Personal Best score on the Home Page and Result screen.
- **Settings Menu (`ScreenController.cs`, `AudioManager.cs`, `EffectsManager.cs`):** Accessible from both the Home Page and Pause Menu with `PlayerPrefs`-persisted **Music Volume**, **SFX Volume** (with live audio preview), **Mute All**, **Screen Shake**, and **Fullscreen** toggles.
- **Audio (`AudioManager.cs`):** Looping 120 BPM synthwave soundtrack (with optional custom MP3/WAV support) plus event-driven SFX for typing hits, typos, explosions, shield deflects, base breaches, wave transitions, Victory, and Game Over.
- **Visuals & Game Feel (`EffectsManager.cs`, `PlayerShip.cs`, `WordDisplay.cs`):** Custom cel-shaded spaceship sprites, 1920×1080 cosmic menu artwork, Oswald Bold & Roboto-Bold typography, 60-star parallax starfield, proportional translucent word pills, lock-on tracer, muzzle recoil, particle explosions, and damped screen shake.
- **Tactical HUD & RELAY AI (`HUDController.cs`, `RelayAI.cs`):** Floating glass HUD pills, 8 graphical life bars, animated Charge bar, pinpoint alerts, first-encounter enemy tips, absorbed-hit rule hints, and progressive RELAY text scrambling as Lives drop.

---

## Architecture & Design Patterns

![TypeStrike Architecture Diagram](docs/architecture-diagram.png)

Pure gameplay logic is decoupled from Unity `MonoBehaviour` wrappers so core systems can be unit tested in EditMode:

- **Singleton:** `GameManager`, `ScoreTracker`, `AudioManager`, `EffectsManager`, `PoolManager`, `ScreenController`, `WaveDirector`, `RelayAI`, `GoogleAuthManager`
- **State Pattern:** `GameFlowStateMachine` (`Menu`, `Playing`, `WaveBreak`, `Paused`, `Won`, `GameOver`) and `EnemyStateMachine`
- **Observer Pattern:** Decoupled C# events (`OnLetterTyped`, `OnShipDestroyed`, `OnReachedBase`, `OnHullChanged`, `OnChargeChanged`, `OnShieldChanged`, `OnShotAbsorbed`, `OnWaveStarted`, `OnWaveCleared`, `OnBossPhaseChanged`, `OnGameOver`, `OnGameWon`)
- **Command Pattern:** `InputHandler` with `TypeLetterCommand`, `CancelLockCommand`, `ChargeBurstCommand`, `ShowHelpCommand`, `PauseCommand`
- **Factory Pattern:** `EnemyFactory` spawning configured craft from `EnemyData` ScriptableObjects
- **Object Pool:** `PoolManager` pooling laser bolts (`Bolt`) via Unity's `ObjectPool<T>`

---

## Project Structure

```text
Assets/
├── Audio/                  # Sound assets & custom victory/defeat clips
├── Data/                   # ScriptableObjects: EnemyData, MainWordBank, Wave1–Wave6
├── Prefabs/                # Ship, Bolt, and Ally Pod prefabs
├── Resources/
│   └── UI/                 # CosmicMenuBg.png menu artwork
├── Scenes/
│   └── SampleScene.unity   # Main playable scene
├── Scripts/
│   ├── Audio/              # AudioManager (SFX, music & persisted volume settings)
│   ├── Core/               # GameManager, GameFlowStateMachine, HullTracker, ScoreCalculator/Tracker, GoogleAuthManager
│   ├── Data/               # EnemyData, WaveData, WordBank, WordPicker
│   ├── Editor/             # GameSetupHelper, ShipSpriteGenerator
│   ├── Effects/            # EffectsManager (starfield, screen shake, debris)
│   ├── Enemies/            # EnemyShip, Scout, Raider, Tank, ShieldedCruiser, ShieldController, EscortPod, OvermindBoss
│   ├── Infrastructure/     # PoolManager (ObjectPool<Bolt>)
│   ├── Input/              # TypingInput, TypingSession, InputHandler & commands
│   ├── Logic/              # RuleEvaluator (Boolean rules & De Morgan proofs)
│   ├── Player/             # PlayerShip, Bolt, ChargeMeter
│   ├── UI/                 # HUDController, ScreenController, WordDisplay, RelayAI
│   └── Waves/              # WaveDirector, EnemyFactory
├── Sprites/                # Cel-shaded ship & escort pod sprites
└── Tests/
    └── EditMode/           # 20 NUnit test suites covering pure C# logic, auth & formatting
```

---

## Getting Started & Running Tests

1. **Open Project:** Open the repository folder in **Unity `6000.6.0f1`** (Unity 6) with URP 2D.
2. **Configure Google Sign-In (Local Only):** Copy [`Assets/StreamingAssets/google_oauth.example.json`](Assets/StreamingAssets/google_oauth.example.json) to `Assets/StreamingAssets/google_oauth.json` (gitignored) and paste your own Google Desktop OAuth credentials:
   ```json
   {
     "client_id": "YOUR_DESKTOP_CLIENT_ID.apps.googleusercontent.com",
     "client_secret": "YOUR_CLIENT_SECRET"
   }
   ```
3. **Open Scene & Play:** Load `Assets/Scenes/SampleScene.unity`, set the Game view to **16:9 Aspect**, and press **Play**.
4. **Run Unit Tests:** Open **`Window > General > Test Runner`**, select **`EditMode`**, and click **`Run All`** to run all **20** NUnit test fixtures in `Assets/Tests/EditMode/`.
5. **Build Standalone (Windows):** Open **`File > Build Profiles`**, select **Windows**, verify `Assets/Scenes/SampleScene.unity` is enabled, and click **`Build`**.

---

## Contributing

Contributions, bug reports, and feature ideas are welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) before opening a Pull Request.

## Credits

- **Team:** Qamar Abbas, Qadir Bux, Musa Gulfam, and Abdul Kabeer Ali Khan
- **Genre Inspiration:** Inspired by Dominic Szablewski's classic typing shooter *ZType* (all TypeStrike code, Boolean shield mechanics, boss logic, art, audio, and levels are original).

## License

This project is open-source and licensed under the **MIT License** — see the [LICENSE](LICENSE) file for details.
