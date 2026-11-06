# TypeStrike: Project Rules for AI Coding Agents

## Project
TypeStrike is a 2D typing shooter in Unity (C#) for the course EC-334 Game Design and Development.
Enemy ships descend with words; the player types a word to lock on and destroy the ship.
Shielded Cruisers follow a Boolean Shield Protocol (truth tables and De Morgan's Law).
The student must be able to explain every line of this code in a viva, so keep it simple and readable.

## Tech
- Unity 2D, orthographic camera, fixed vertical screen, PC build. Unity version: [FILL IN, e.g. 6000.x or 2022 LTS].
- Input: Unity Input System, text typing via `Keyboard.current.onTextInput`; special keys: Backspace, Space, F1, Esc.
- UI text: TextMeshPro. Pooling: `UnityEngine.Pool.ObjectPool<T>`. Data: ScriptableObjects.
- Tests: Unity Test Framework (NUnit), EditMode tests in `Assets/Tests/EditMode`.
- Scripts live in `Assets/Scripts` (assembly `TypeStrike.Runtime`), namespace `TypeStrike.<Folder>`.

## Architecture (must match the CRC cards)
Folders under `Assets/Scripts`: Core, Input, Player, Enemies, Logic, Waves, Data, UI, Audio, Effects, Infrastructure.
- Core: `GameManager` (singleton), `IGameState` + MenuState, PlayingState, WaveBreakState, PausedState, WonState, GameOverState, `ScoreTracker`.
- Input: `InputHandler`, `IGameCommand` + TypeLetterCommand, CancelLockCommand, ChargeBurstCommand, ShowHelpCommand, PauseCommand, `TypingInput`.
- Player: `PlayerShip`, `Bolt`, `ChargeMeter`.
- Enemies: `EnemyShip` (abstract base, state machine), Scout, Raider, Tank, `ShieldedCruiser`, `EscortPod`, `OvermindBoss`, `ShieldController`.
- Logic: `RuleEvaluator` (static, pure, already written; do not add Unity code to it).
- Waves/Data: `WaveDirector`, `EnemyFactory`, `WordBank`, `EnemyData`, `WaveData` (ScriptableObjects).
- UI/Audio/Effects: `WordDisplay`, `HUDController`, `RelayAI`, `ScreenController`, `AudioManager`, `EffectsManager`.
- Infrastructure: `PoolManager`.
Patterns: Singleton (GameManager), State (game flow, enemies, boss), Observer (C# events), Command (input), Factory (EnemyFactory), Object Pool.

## Events (C# `event Action<...>`, no direct calls between unrelated systems)
OnLetterTyped(char, bool correct), OnChargeChanged(int), OnShieldChanged(bool), OnShotAbsorbed, OnShipDestroyed(int points),
OnAllyDestroyed, OnReachedBase(int damage), OnWaveStarted(int), OnWaveCleared, OnBossPhaseChanged(int), OnGameWon, OnGameOver.
Always unsubscribe in `OnDisable`/`OnDestroy`.

## Game rules and constants (single source of truth; put numbers in ScriptableObjects or a `GameConfig`, never magic numbers)
- Hull 8. Base damage: Scout 1, Raider 1, Shielded Cruiser 1, Tank 2. Max 12 ships on screen.
- Charge 0..100: +10 per clean word, -20 per typo, -10 per cancelled lock, +30 when an escort pod docks. C = Charge == 100. Space = Charge Burst (needs C), kills all non-boss ships in the lower half, resets Charge to 0.
- Shield timer on Shielded Cruiser: 3.0 s up, 1.5 s down (S = shield up).
- Rule 1 `Vulnerable(S, C) = !S || C`. Rule 2 `SpawnAllowed(F, B) = !F && !B`. Rule 3 `NoPenalty(W, A) = !W || !A`.
- Boss phase 2: `BossExposedPhase2(S1, S2) = !S1 || !S2`. Phase 3 is a stretch goal. Boss Scouts between phases spawn through EnemyFactory directly (outside Rule 2).
- Absorbed hit: no damage, word resets, combo drops one step. Typo: combo resets to x1, Charge -20.
- Score: 10 per correct letter x combo multiplier (x1..x5, +1 step per 5 clean words); bonuses Scout 50, Raider 60, Cruiser 100, Tank 150, boss phase 500, wave clear 100.
- Escort pod destroyed: Hull -1, combo reset. Pod docking: +50 points, +30 Charge.
- The spawner never puts two ships with the same first letter on screen. Lock-on picks the lowest matching ship.

## Coding rules
- Keep logic that does not need Unity in plain C# classes so it can be unit tested (e.g. `TypingSession` for word progress).
- No `GameObject.Find`, no `FindObjectOfType` in Update, no per-frame allocations. Use pooling for bolts, enemies, effects.
- One class per file, file name = class name. Short XML or `//` comments saying WHY, not what.
- Use `[SerializeField] private` fields instead of public fields. Use enums for states.
- Every rule from the section above must call `RuleEvaluator`; never re-implement a Boolean rule inline.

## Workflow rules
- Plan first: write a short task list and wait for approval before editing more than 3 files.
- Never edit `.meta` files, `Library/`, `Temp/`, `Packages/manifest.json` without asking.
- Do not hand-write scene or prefab YAML. Tell me the exact steps to do in the Unity Editor (or use Unity MCP tools if connected).
- After each task: say which files changed, how to test it in Play mode, and add or update EditMode tests if logic was added.
- Do not add features outside the current sprint. If something is missing, ask.
