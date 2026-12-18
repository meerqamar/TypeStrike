# Contributing to TypeStrike

Thank you for your interest in contributing to **TypeStrike**! All bug reports, gameplay ideas, word-pack additions, and pull requests are welcome.

## Development Setup

1. **Fork & Clone** this repository.
2. **Open in Unity:** Load the project folder in **Unity `6000.6.0f1`** (Unity 6, URP 2D).
3. **Configure Local Google Sign-In (Optional for testing auth):**
   - Copy `Assets/StreamingAssets/google_oauth.example.json` to `Assets/StreamingAssets/google_oauth.json`.
   - Paste your own Google Cloud **Desktop App** OAuth 2.0 `client_id` and `client_secret` into `google_oauth.json` (this file is gitignored — never commit real credentials).
4. **Open Main Scene:** `Assets/Scenes/SampleScene.unity` and press **Play** (16:9 aspect ratio recommended).

## Coding & Architecture Guidelines

- Keep pure gameplay logic decoupled from Unity `MonoBehaviour` wrappers so it remains unit-testable in EditMode (see `RuleEvaluator`, `ScoreCalculator`, `HullTracker`, `BossLogic`).
- Prefer C# events (Observer pattern) over tight cross-system references, and always unsubscribe in `OnDisable()`.
- Never commit secrets, personal `google_oauth.json` files, or build artifacts.

## Running Tests Before Opening a PR

1. In Unity, open **`Window > General > Test Runner`**.
2. Switch to the **`EditMode`** tab and click **`Run All`**.
3. Ensure all **20** NUnit test suites in `Assets/Tests/EditMode/` pass.

## Submitting a Pull Request

1. Create a feature branch from `main` (e.g., `feat/new-word-pack` or `fix/shield-visual`).
2. Keep commits clear and focused.
3. Open a Pull Request describing what you changed and how you tested it.
