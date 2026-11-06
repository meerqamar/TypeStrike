# TypeStrike: Unity + Antigravity Guide

## A. One-time setup (about 30 minutes)

1. **Unity project.** Create a new 2D project (Built-in 2D template is simplest). Install packages from Package Manager: **Input System** (accept the backend restart), **TextMeshPro** (then Window > TextMeshPro > Import TMP Essential Resources), **Test Framework** (usually already there).
2. **Git.** In the project root: `git init`, add the standard Unity `.gitignore` (ignore `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`), commit, push to a shared GitHub repo. All four members use the same repo, one branch per feature.
3. **Copy this kit into the project root** (merge `Assets/`): `AGENTS.md`, `Assets/Scripts/...`, `Assets/Tests/...`. Open Unity once so it compiles. Open Window > General > Test Runner > EditMode > Run All. The `RuleEvaluatorTests` should all pass (green). This proves the De Morgan rules before any game code exists.
4. **Open the project folder in Antigravity** (File > Open Folder, choose the Unity project root, not `Assets`). Antigravity reads `AGENTS.md` from the root as project rules. Fill in your Unity version inside `AGENTS.md`.
5. **Agent mode.** Start with *Review-driven* or *Agent-assisted* (not full autopilot) so you read every change. You need to explain the code in the viva.
6. **Connect Unity to Antigravity (optional but useful).**
   - *Unity MCP route* (from the Android Developers guide "Use Antigravity with Unity MCP"): install Unity's **AI Assistant** package, then in Unity open Project Settings > AI > Unity MCP Server, go to Integrations > Gemini, click Configure (indicator turns green), make sure Unity Bridge says Running, pick the tools you want, copy the Example Configuration, then use Integrations > Gemini > Locate and paste it into the `settings.json` it opens. This lets the agent act in the Editor (for example capture the scene view). Check that the AI Assistant package is available on your Unity account/plan.
   - *Script editor route:* a community package `com.unity.ide.antigravity` exists for setting Antigravity as Unity's script editor and generating `.vscode` config. It is third-party, so read its repo before installing.
   - Without either: it still works. Antigravity edits `.cs` files, Unity recompiles automatically when you switch back.

## B. How to work with the agent

- One prompt = one small task. Ask for a **plan first**, approve it, then let it write code.
- After every task: switch to Unity, fix compile errors (paste them back to the agent), press Play, test, run EditMode tests, **commit**.
- The agent cannot reliably wire scenes and prefabs. Do those steps in the Unity Editor (or via Unity MCP). Ask it: "give me the exact Editor steps".
- Before each viva/demo, ask: "Explain `<ClassName>` line by line in simple words, and list what to say about its CRC card."
- Check your course rules on AI-assisted code and mention the tool use if required.

## C. Kickoff prompt (paste first, Planning mode)

```
Read AGENTS.md and the existing files in Assets/Scripts and Assets/Tests.
Create the folder structure from the Architecture section and empty namespaced stubs
(class + file only, no logic) for every class listed there, except RuleEvaluator which already exists.
Then give me a task list for Sprint 1 and wait for approval.
```

## D. Sprint prompts

Each sprint ends with a playable build. Acceptance criteria are what you test yourself.

### Sprint 1 (Weeks 1-2): Foundation
**1.1 WordBank**
```
Implement WordBank as a ScriptableObject with three tiers: short (3-4 letters), medium (5-7), long (8-10),
60 lowercase common English words per tier, no duplicates. Add GetWord(minLen, maxLen, excludedFirstLetters)
which avoids the last 10 words returned. Add EditMode tests: length range respected, excluded first letters
never returned, no repeats within 10 calls.
```
**1.2 Typing core**
```
Implement TypingSession as a plain C# class (no Unity types): holds the current word, typed index,
returns Correct / Typo / Completed for each char. Then TypingInput (MonoBehaviour) that listens to
Keyboard.current.onTextInput, uses RuleEvaluator.Eligible to lock the lowest matching ship on the first letter,
advances via TypingSession, raises OnLetterTyped, and handles Backspace cancel. Add EditMode tests for TypingSession.
Use IGameCommand + TypeLetterCommand + InputHandler as in AGENTS.md.
```
**1.3 Ship, Scout, word display**
```
Implement abstract EnemyShip (states Spawning, Descending, Locked, Dying, ReachedBase), Scout, and WordDisplay
(TextMeshPro, typed letters coloured). Ships descend toward a base line. PlayerShip is fixed at the bottom centre
and rotates toward the locked target. Give me the Editor steps for the scene (camera, base line, prefabs).
```
**Acceptance:** you type a word, the ship locks, letters colour, completing it destroys the ship; a ship crossing the base line logs a message.

### Sprint 2 (Weeks 3-4): Core loop
```
Implement GameManager (singleton), IGameState with all six states, Hull (8), ScoreTracker (score, combo x1..x5,
accuracy, WPM) and the C# events from AGENTS.md. Subscribe/unsubscribe correctly.
```
```
Implement PoolManager (UnityEngine.Pool), Bolt, EnemyData and WaveData ScriptableObjects, EnemyFactory, and WaveDirector
(spawn schedule, 12-ship limit using RuleEvaluator.SpawnAllowed, wave cleared detection). Add Raider and Tank.
Make waves 1 and 2 from the table in the proposal.
```
```
Implement HUDController: score, combo, Hull, Charge meter placeholder, wave number, WPM, accuracy. Update only on events.
```
**Acceptance:** waves 1-2 playable from menu to Game Over, score and Hull update correctly.

### Sprint 3 (Weeks 5-6): Shield Protocol
```
Implement ChargeMeter (+10 clean word, -20 typo, -10 cancel, +30 pod dock, IsCharged when 100), ShieldController
(3.0 s up / 1.5 s down, raises OnShieldChanged), and ShieldedCruiser whose IsVulnerable uses
RuleEvaluator.Vulnerable(S, C). When not vulnerable: absorb the hit, reset the word, drop combo one step,
raise OnShotAbsorbed. Add the LOCKED / EXPOSED indicator above the ship with the rule text.
```
```
Implement EscortPod (green word, docking bonus, Rule 3 via RuleEvaluator.NoPenalty, OnAllyDestroyed),
RelayAI (hint after 3 absorbed hits on one ship, rule reminder after 5, first-appearance tips) and a help panel on F1
showing the rule forms and De Morgan's Law. Build waves 3 and 4.
```
**Acceptance:** with shield up and Charge < 100 the word is absorbed; at Charge 100 or shield down it destroys the ship; destroying a pod costs Hull.

### Sprint 4 (Weeks 7-8): Boss and integration
```
Implement OvermindBoss: 16-word health, phase 1 uses Rule 1, phase 2 uses two ShieldControllers (S1, S2) with
RuleEvaluator.BossExposedPhase2. Raise OnBossPhaseChanged. Spawn between-phase Scouts via EnemyFactory
(outside Rule 2). Add wave 5 and 6, Charge Burst (Space), win/lose flow and a result screen with score,
accuracy, WPM, best combo.
```
```
Balance pass: move every number into ScriptableObjects or GameConfig and list them in a table for me to tune.
```
**Acceptance:** full run from wave 1 to boss to Won, and a run that ends in Game Over. Playtest with 5 classmates.

### Sprint 5 (Week 9): Polish
```
Implement EffectsManager (explosion, shield spark, screen shake, red flash, floating text, pooled) and AudioManager
(subscribes to events). Add menus (start, pause, restart). List the free assets I need to import and where to put them.
```
```
Review the whole project against the CRC cards and the proposal. List mismatches (missing classes, wrong responsibilities,
direct calls that should be events) and fix them one by one with my approval.
```
**Acceptance:** Windows build runs without errors; README with controls and credits (ZType credited as inspiration).

## E. Useful follow-up prompts
- "Add EditMode tests for the logic you just wrote."
- "I get this compile error: <paste>. Fix it without changing public APIs."
- "Explain this class in simple words as if I must defend it in a viva."
- "Profile for allocations in Update and fix them."
