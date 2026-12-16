using System;
using UnityEngine;
using TMPro;
using TypeStrike.Core;
using TypeStrike.Data;
using TypeStrike.Logic;
using TypeStrike.Player;
using TypeStrike.UI;

namespace TypeStrike.Enemies
{
    /// <summary>
    /// Phase identifiers for the Overmind Boss encounter.
    /// </summary>
    public enum BossPhase
    {
        Phase1 = 1,
        Phase2 = 2,
        Defeated = 3
    }

    /// <summary>
    /// Pure C# state machine and damage evaluator for the Overmind Boss encounter.
    /// Manages 16-word health pool, Phase 1 Boolean shield (Rule 1: !S || C),
    /// Phase 2 Generator exposure (Rule: !S1 || !S2), and phase transitions with zero Unity types.
    /// 100% unit testable in EditMode.
    /// </summary>
    public class BossLogic
    {
        public const int MaxWords = 16;
        public const int Phase1Words = 8;
        public const int Phase2Words = 8;
        public const int PhaseScoreBonus = 500;

        public int RemainingWords { get; private set; }
        public BossPhase CurrentPhase { get; private set; }

        public bool IsPhase1ShieldUp { get; set; } = true;
        public bool Generator1Up { get; set; } = true;
        public bool Generator2Up { get; set; } = true;

        public BossLogic(int initialWords = MaxWords)
        {
            RemainingWords = initialWords;
            CurrentPhase = BossPhase.Phase1;
        }

        /// <summary>
        /// Phase 1 Boolean Shield Rule: NOT(S && !C) == !S || C.
        /// Exposed when shield is DOWN or player has 100% Charge.
        /// </summary>
        public bool IsVulnerablePhase1(bool isPlayerCharged)
        {
            return RuleEvaluator.Vulnerable(IsPhase1ShieldUp, isPlayerCharged);
        }

        /// <summary>
        /// Phase 2 Dual Generator Rule: NOT(S1 && S2) == !S1 || !S2.
        /// Exposed when at least one generator is destroyed / down.
        /// </summary>
        public bool IsExposedPhase2()
        {
            return RuleEvaluator.BossExposedPhase2(Generator1Up, Generator2Up);
        }

        /// <summary>
        /// Checks whether the boss can take damage in its current phase.
        /// </summary>
        public bool CanTakeDamage(bool isPlayerCharged)
        {
            if (CurrentPhase == BossPhase.Phase1)
            {
                return IsVulnerablePhase1(isPlayerCharged);
            }
            if (CurrentPhase == BossPhase.Phase2)
            {
                return IsExposedPhase2();
            }
            return false;
        }

        /// <summary>
        /// Registers a completed word on the boss.
        /// Decrements health if vulnerable. Advances phase at 8 words, and defeats boss at 0 words.
        /// Returns true if hit was accepted (damaged), false if absorbed.
        /// </summary>
        public bool RegisterWordDefeated(bool isPlayerCharged, out bool phaseChanged)
        {
            phaseChanged = false;

            if (!CanTakeDamage(isPlayerCharged))
            {
                return false; // Shot absorbed!
            }

            RemainingWords = Math.Max(0, RemainingWords - 1);

            if (CurrentPhase == BossPhase.Phase1 && RemainingWords <= Phase2Words)
            {
                CurrentPhase = BossPhase.Phase2;
                phaseChanged = true;
            }
            else if (RemainingWords == 0)
            {
                CurrentPhase = BossPhase.Defeated;
                phaseChanged = true;
            }

            return true;
        }

        public void Reset()
        {
            RemainingWords = MaxWords;
            CurrentPhase = BossPhase.Phase1;
            IsPhase1ShieldUp = true;
            Generator1Up = true;
            Generator2Up = true;
        }
    }

    /// <summary>
    /// Final confrontation Boss flagship (Wave 6).
    /// Manages two combat phases governed by Boolean laws (Phase 1: !S || C, Phase 2: !S1 || !S2),
    /// drives ShieldController & dual generator visuals, spawns between-phase Scouts,
    /// and triggers Victory upon defeat.
    /// </summary>
    public class OvermindBoss : EnemyShip
    {
        public const int BossBaseDamage = 8; // Crossing base line ends the run per Proposal Sec 1.6
        public const int BossScoreValue = 500;

        public override int BaseDamage => BossBaseDamage;
        public override int ScoreValue => BossScoreValue;

        [Header("Word Source")]
        [SerializeField] private WordBank wordBank;

        private readonly BossLogic _logic = new BossLogic();
        private ShieldController _phase1Shield;
        private readonly ShieldCycleLogic _gen1Cycle = new ShieldCycleLogic(startsUp: true);
        private readonly ShieldCycleLogic _gen2Cycle = new ShieldCycleLogic(startsUp: false);

        private Action _onPhase2ScoutWave;
        private SpriteRenderer _shieldRing;
        private SpriteRenderer _hpBarFill;
        private TextMeshPro _bossStatusText;
        private float _hoverTime;
        private float _absorbFlashTimer;
        private static Sprite s_ringSprite;
        private static TMP_FontAsset s_bossFont;

        /// <summary>
        /// Raised when the boss transitions between phases: (int newPhaseNumber).
        /// </summary>
        public static event Action<int> OnBossPhaseChanged;

        /// <summary>
        /// Raised when a shot is absorbed by boss shields.
        /// </summary>
        public static event Action OnShotAbsorbed;

        public BossLogic Logic => _logic;
        public BossPhase CurrentPhase => _logic.CurrentPhase;
        public int RemainingWords => _logic.RemainingWords;
        public bool IsPlayerCharged => ChargeMeter.Instance != null && ChargeMeter.Instance.IsCharged;

        /// <summary>
        /// Initializes a complete, playable runtime Overmind Boss with visuals, shields, HP bar, and WordDisplay.
        /// </summary>
        public void ConfigureRuntimeBoss(WordBank bank, Sprite hullSprite, Action onPhase2ScoutWave)
        {
            wordBank = bank;
            _onPhase2ScoutWave = onPhase2ScoutWave;
            SetSpeed(0.08f); // Very slow menacing descent per Proposal Sec 1.6

            // Attach ShieldController for Phase 1 cycle (3.0s UP / 1.5s DOWN)
            _phase1Shield = GetComponent<ShieldController>();
            if (_phase1Shield == null)
            {
                _phase1Shield = gameObject.AddComponent<ShieldController>();
            }
            _phase1Shield.OnShieldChanged += isUp =>
            {
                _logic.IsPhase1ShieldUp = isUp;
                RefreshBossVisuals();
            };
            _logic.IsPhase1ShieldUp = _phase1Shield.IsShieldUp;

            BuildBossVisuals(hullSprite);
            AssignNextWord();
            RefreshBossVisuals();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            ChargeMeter.OnChargeChanged += HandleChargeChanged;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            ChargeMeter.OnChargeChanged -= HandleChargeChanged;
        }

        protected override void Update()
        {
            base.Update();
            if (!IsAlive) return;

            // Gentle horizontal hover sway so the Overmind feels alive
            _hoverTime += Time.deltaTime;
            Vector3 pos = transform.position;
            pos.x = Mathf.Sin(_hoverTime * 0.7f) * 1.4f;
            transform.position = pos;

            // Phase 2: Cycle two independent shield generators (S1: 3.0s UP/1.8s DOWN, S2: 2.5s UP/1.8s DOWN)
            if (CurrentPhase == BossPhase.Phase2)
            {
                bool changed = false;
                if (_gen1Cycle.AdvanceTime(Time.deltaTime, 3.0f, 1.8f))
                {
                    _logic.Generator1Up = _gen1Cycle.IsShieldUp;
                    changed = true;
                }
                if (_gen2Cycle.AdvanceTime(Time.deltaTime, 2.5f, 1.8f))
                {
                    _logic.Generator2Up = _gen2Cycle.IsShieldUp;
                    changed = true;
                }
                if (changed)
                {
                    RefreshBossVisuals();
                }
            }

            // Flash feedback recovery after absorbed hit
            if (_absorbFlashTimer > 0f)
            {
                _absorbFlashTimer = Mathf.Max(0f, _absorbFlashTimer - Time.deltaTime);
                if (_absorbFlashTimer <= 0f)
                {
                    RefreshBossVisuals();
                }
            }
        }

        private void HandleChargeChanged(int _)
        {
            RefreshBossVisuals();
        }

        public override void OnWordCompleted()
        {
            bool hitAccepted = _logic.RegisterWordDefeated(IsPlayerCharged, out bool phaseChanged);

            if (!hitAccepted)
            {
                // Shot absorbed by boss shield!
                Debug.Log($"[OvermindBoss] Shot absorbed! Phase: {CurrentPhase}");
                _absorbFlashTimer = 0.4f;
                if (_shieldRing != null)
                {
                    _shieldRing.color = new Color(1f, 0.30f, 0.48f, 0.95f);
                }
                if (_bossStatusText != null)
                {
                    _bossStatusText.text = "<color=#FF4D6D>SHIELD BLOCKED!</color>";
                }

                OnShotAbsorbed?.Invoke();

                if (WordDisplayComponent != null && !string.IsNullOrEmpty(Word))
                {
                    WordDisplayComponent.SetWord(Word);
                }
                return;
            }

            // Hit landed!
            Debug.Log($"[OvermindBoss] Word defeated! Words remaining: {RemainingWords}/{BossLogic.MaxWords}");
            Effects.EffectsManager.Instance?.SpawnDebrisBurst(transform.position, new Color(1f, 0.45f, 0.85f));
            RefreshBossVisuals();

            if (phaseChanged)
            {
                OnBossPhaseChanged?.Invoke((int)CurrentPhase);

                if (CurrentPhase == BossPhase.Phase2)
                {
                    _logic.Generator1Up = _gen1Cycle.IsShieldUp;
                    _logic.Generator2Up = _gen2Cycle.IsShieldUp;
                    _onPhase2ScoutWave?.Invoke();
                    RelayAI.Instance?.Broadcast("OVERMIND PHASE 2! Dual Generators active: exposed when S1 or S2 drops (!S1 || !S2)!");
                    RefreshBossVisuals();
                }
                else if (CurrentPhase == BossPhase.Defeated)
                {
                    HandleDefeat();
                    return;
                }
            }

            // Assign next word from WordBank for subsequent typing
            AssignNextWord();
        }

        private void AssignNextWord()
        {
            if (wordBank != null)
            {
                var excluded = Waves.EnemyFactory.GetActiveFirstLetters(EnemyShip.ActiveShips);
                string nextWord = wordBank.GetWord(5, 8, excluded);
                if (!string.IsNullOrEmpty(nextWord))
                {
                    SetWord(nextWord);
                    return;
                }
            }

            SetWord("overmind");
        }

        private void HandleDefeat()
        {
            Debug.Log("[OvermindBoss] BOSS DEFEATED! Triggering Game Victory.");
            Effects.EffectsManager.Instance?.SpawnDebrisBurst(transform.position, new Color(0.30f, 0.92f, 1f));

            if (GameManager.Instance != null)
            {
                GameManager.Instance.HandleGameWon();
            }

            gameObject.SetActive(false);
        }

        private void BuildBossVisuals(Sprite hullSprite)
        {
            // 1. Flagship Hull Sprite
            var hullGO = new GameObject("BossHull");
            hullGO.transform.SetParent(transform, false);
            hullGO.transform.localScale = Vector3.one * 2.1f;
            var hullSr = hullGO.AddComponent<SpriteRenderer>();
            hullSr.sprite = hullSprite;
            hullSr.color = new Color(1f, 0.72f, 0.90f, 1f); // Royal crimson-violet boss tint
            hullSr.sortingOrder = 25;

            // 2. Boss Shield Ring
            var ringGO = new GameObject("BossShieldRing");
            ringGO.transform.SetParent(transform, false);
            ringGO.transform.localScale = Vector3.one * 1.95f;
            _shieldRing = ringGO.AddComponent<SpriteRenderer>();
            _shieldRing.sprite = GetRingSprite();
            _shieldRing.sortingOrder = 40;

            // 3. Boss Health Bar (above hull)
            var barBgGO = new GameObject("BossHPTrack");
            barBgGO.transform.SetParent(transform, false);
            barBgGO.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            barBgGO.transform.localScale = new Vector3(2.8f, 0.16f, 1f);
            var barBgSr = barBgGO.AddComponent<SpriteRenderer>();
            barBgSr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            barBgSr.color = new Color(0.12f, 0.06f, 0.25f, 0.92f);
            barBgSr.sortingOrder = 48;

            var barFillGO = new GameObject("BossHPFill");
            barFillGO.transform.SetParent(transform, false);
            barFillGO.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            barFillGO.transform.localScale = new Vector3(2.74f, 0.11f, 1f);
            _hpBarFill = barFillGO.AddComponent<SpriteRenderer>();
            _hpBarFill.sprite = barBgSr.sprite;
            _hpBarFill.color = new Color(1f, 0.28f, 0.52f, 1f);
            _hpBarFill.sortingOrder = 49;

            // 4. Boss Title & Phase / Shield Status Text
            var statusGO = new GameObject("BossStatusText");
            statusGO.transform.SetParent(transform, false);
            statusGO.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            _bossStatusText = statusGO.AddComponent<TextMeshPro>();
            if (s_bossFont == null)
            {
                s_bossFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF");
            }
            if (s_bossFont != null) _bossStatusText.font = s_bossFont;
            _bossStatusText.fontSize = 2.0f;
            _bossStatusText.fontStyle = FontStyles.Bold;
            _bossStatusText.characterSpacing = 1.5f;
            _bossStatusText.alignment = TextAlignmentOptions.Center;
            var smr = _bossStatusText.GetComponent<MeshRenderer>();
            if (smr != null) smr.sortingOrder = 56;

            // 5. Boss WordDisplay Pill (below the flagship so it never overlaps HP bar)
            var wordGO = new GameObject("BossWordDisplay");
            wordGO.transform.SetParent(transform, false);
            var tmp = wordGO.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            var wd = wordGO.AddComponent<WordDisplay>();
            wordGO.transform.localPosition = new Vector3(0f, -1.05f, 0f);
            AttachWordDisplay(wd);
        }

        private void RefreshBossVisuals()
        {
            bool exposed = _logic.CanTakeDamage(IsPlayerCharged);

            if (_hpBarFill != null)
            {
                float ratio = Mathf.Clamp01((float)RemainingWords / BossLogic.MaxWords);
                _hpBarFill.transform.localScale = new Vector3(2.74f * ratio, 0.11f, 1f);
                _hpBarFill.color = CurrentPhase == BossPhase.Phase1
                    ? new Color(1f, 0.30f, 0.52f, 1f)
                    : new Color(1f, 0.65f, 0.20f, 1f);
            }

            if (_shieldRing != null)
            {
                _shieldRing.enabled = !exposed || (CurrentPhase == BossPhase.Phase1 && _logic.IsPhase1ShieldUp);
                if (_shieldRing.enabled)
                {
                    _shieldRing.color = exposed
                        ? new Color(1f, 0.82f, 0.30f, 0.72f)
                        : new Color(0.88f, 0.22f, 1f, 0.80f);
                }
            }

            if (_bossStatusText != null)
            {
                if (CurrentPhase == BossPhase.Phase1)
                {
                    string stateStr = exposed
                        ? "<color=#4CF2A8>EXPOSED</color>"
                        : "<color=#FF5A7A>SHIELD LOCKED</color>";
                    _bossStatusText.text = $"<color=#FFFFFF>OVERMIND P1 ({RemainingWords}/{BossLogic.MaxWords})</color>  |  {stateStr}";
                }
                else
                {
                    string s1 = _logic.Generator1Up ? "<color=#FF5A7A>S1:ON</color>" : "<color=#4CF2A8>S1:OFF</color>";
                    string s2 = _logic.Generator2Up ? "<color=#FF5A7A>S2:ON</color>" : "<color=#4CF2A8>S2:OFF</color>";
                    string stateStr = exposed ? "<color=#4CF2A8>EXPOSED</color>" : "<color=#FF5A7A>LOCKED</color>";
                    _bossStatusText.text = $"<color=#FFD166>OVERMIND P2 ({RemainingWords}/{BossLogic.MaxWords})</color>  {s1} {s2}  {stateStr}";
                }
            }
        }

        private static Sprite GetRingSprite()
        {
            if (s_ringSprite != null) return s_ringSprite;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            float outerR = size * 0.48f;
            float innerR = size * 0.40f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = 0f;
                    if (d <= outerR && d >= innerR)
                    {
                        a = Mathf.Sin(((d - innerR) / (outerR - innerR)) * Mathf.PI) * 0.92f;
                    }
                    else if (d < innerR)
                    {
                        a = 0.10f * (d / innerR);
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            s_ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 110f);
            return s_ringSprite;
        }
    }
}
