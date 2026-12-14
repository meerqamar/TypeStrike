using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TypeStrike.Core;
using TypeStrike.Data;
using TypeStrike.Enemies;
using TypeStrike.Player;
using TypeStrike.Waves;

namespace TypeStrike.UI
{
    /// <summary>
    /// Event-driven Heads-Up Display (HUD) controller.
    /// Strictly adheres to AGENTS.md: updates exclusively via C# events.
    /// Renders high-contrast modern sci-fi HUD elements with visual health pips,
    /// dynamic charge progress bars, and glowing combo indicators.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("UI Text Elements (TextMeshPro)")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text comboText;
        [SerializeField] private TMP_Text hullText;
        [SerializeField] private TMP_Text waveText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text chargeText;
        [SerializeField] private float waveStartBannerDuration = 2.4f;

        private GameObject _topBar;
        private TextMeshProUGUI _breachBannerText;
        private float _breachBannerTimer;
        private TextMeshProUGUI _waveBannerText;
        private float _waveBannerTimer;
        private bool _hudVisible = true;

        #region Pure Formatting Helpers (100% Unit Test Preserved)

        public static string FormatScore(int score) =>
            $"SCORE: {Math.Max(0, score):D5}";

        public static string FormatCombo(int combo) =>
            combo > 1 ? $"COMBO x{combo}" : string.Empty;

        public static string FormatHull(int current, int max) =>
            $"HULL: {Math.Max(0, current)}/{max}";

        public static string FormatWave(int waveNumber) =>
            $"WAVE {Math.Max(1, waveNumber)}";

        public static string FormatWaveTransitionVisual(int waveNumber, bool isStarting) =>
            isStarting
                ? $"<color=#00FFFF><b>WAVE {Math.Max(1, waveNumber)} STARTING</b></color>"
                : $"<color=#00FF88><b>WAVE {Math.Max(1, waveNumber)} COMPLETE</b></color>";

        public static string FormatStats(float wpm, float accuracy) =>
            $"WPM: {Mathf.RoundToInt(Math.Max(0, wpm))} | ACC: {Mathf.RoundToInt(Mathf.Clamp(accuracy, 0f, 100f))}%";

        public static string FormatCharge(int charge, bool isCharged) =>
            isCharged ? "CHARGE: [READY] (SPACE)" : $"CHARGE: {Mathf.Clamp(charge, 0, 100)}%";

        #endregion

        #region Rich Visual Formatting

        public static string FormatHullVisual(int current, int max)
        {
            int safeCurrent = Mathf.Clamp(current, 0, max);
            string activePips = new string('■', safeCurrent);
            string lostPips = new string('□', max - safeCurrent);

            string pipColor = safeCurrent <= 2 ? "#FF3355" : (safeCurrent <= 4 ? "#FFAA00" : "#00FF88");
            return $"<color=#B8B0FF>LIVES:</color> <color={pipColor}>{activePips}</color><color=#445566>{lostPips}</color> ({safeCurrent}/{max})";
        }

        public static string FormatChargeVisual(int charge, bool isCharged)
        {
            if (isCharged || charge >= 100)
            {
                return "<color=#FFD166><b>>> CHARGE [READY] - PRESS [SPACE] <<</b></color>";
            }

            int filled = Mathf.Clamp(charge / 10, 0, 10);
            int empty = 10 - filled;
            string bar = $"<color=#4CE8FF>{new string('■', filled)}</color><color=#2B245C>{new string('■', empty)}</color>";
            return $"<color=#B8B0FF>CHARGE:</color> [ {bar} ] <color=#FFFFFF><b>{charge}%</b></color>";
        }

        public static string FormatComboVisual(int combo)
        {
            if (combo <= 1) return string.Empty;
            if (combo >= 5) return "<color=#FF4D8D><b>MAX COMBO x5</b></color>";
            return $"<color=#FFD166><b>COMBO x{combo}</b></color>";
        }

        public static string FormatScoreVisual(int score) =>
            $"<color=#B8B0FF>SCORE:</color> <color=#FFFFFF><b>{Math.Max(0, score):D5}</b></color>";

        public static string FormatWaveVisual(int wave) =>
            $"<color=#B8B0FF>SECTOR:</color> <color=#4CE8FF><b>0{Math.Max(1, wave)}</b></color>";

        public static string FormatStatsVisual(float wpm, float acc) =>
            $"<color=#B8B0FF>SPEED:</color> <color=#FFFFFF><b>{Mathf.RoundToInt(Math.Max(0, wpm))} WPM</b></color>   <color=#B8B0FF>ACC:</color> <color=#FFFFFF><b>{Mathf.RoundToInt(Mathf.Clamp(acc, 0f, 100f))}%</b></color>";

        #endregion

        private void Awake()
        {
            // Ensure Canvas is never scaled to zero
            transform.localScale = Vector3.one;
            EnsureHUDFrame();
            ConfigureHudTextLayout();
        }

        private void EnsureHUDFrame()
        {
            // Clean cosmic indigo top bar that comfortably encloses both HUD rows (112px height)
            var existingBar = transform.Find("HUD_TopBar");
            if (existingBar == null)
            {
                _topBar = new GameObject("HUD_TopBar", typeof(RectTransform));
                _topBar.transform.SetParent(transform, false);
                _topBar.transform.SetAsFirstSibling(); // Render behind HUD text

                var rt = _topBar.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(0f, 112f);

                var img = _topBar.AddComponent<Image>();
                img.color = new Color(0.08f, 0.05f, 0.22f, 0.80f); // Cosmic deep indigo

                // Subtle cyan-violet bottom divider line
                var border = new GameObject("AccentLine", typeof(RectTransform));
                border.transform.SetParent(_topBar.transform, false);
                var borderRt = border.GetComponent<RectTransform>();
                borderRt.anchorMin = new Vector2(0f, 0f);
                borderRt.anchorMax = new Vector2(1f, 0f);
                borderRt.pivot = new Vector2(0.5f, 0f);
                borderRt.anchoredPosition = Vector2.zero;
                borderRt.sizeDelta = new Vector2(0f, 2f);

                var borderImg = border.AddComponent<Image>();
                borderImg.color = new Color(0.30f, 0.91f, 1f, 0.45f);
            }
            else
            {
                _topBar = existingBar.gameObject;
            }

            // Create Breach Warning Banner below the top bar
            if (transform.Find("HUD_BreachBanner") == null)
            {
                var bannerGO = new GameObject("HUD_BreachBanner", typeof(RectTransform), typeof(TextMeshProUGUI));
                bannerGO.transform.SetParent(transform, false);

                var rt = bannerGO.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -124f);
                rt.sizeDelta = new Vector2(920f, 48f);

                _breachBannerText = bannerGO.GetComponent<TextMeshProUGUI>();
                _breachBannerText.fontSize = 23;
                _breachBannerText.fontStyle = FontStyles.Bold;
                _breachBannerText.alignment = TextAlignmentOptions.Center;
                bannerGO.SetActive(false);
            }

            var waveBanner = transform.Find("HUD_WaveBanner");
            if (waveBanner == null)
            {
                var bannerGO = new GameObject("HUD_WaveBanner", typeof(RectTransform), typeof(TextMeshProUGUI));
                bannerGO.transform.SetParent(transform, false);

                var rt = bannerGO.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.68f);
                rt.anchorMax = new Vector2(0.5f, 0.68f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(900f, 70f);

                _waveBannerText = bannerGO.GetComponent<TextMeshProUGUI>();
                _waveBannerText.fontSize = 34;
                _waveBannerText.fontStyle = FontStyles.Bold;
                _waveBannerText.alignment = TextAlignmentOptions.Center;
                bannerGO.SetActive(false);
            }
            else
            {
                _waveBannerText = waveBanner.GetComponent<TextMeshProUGUI>();
            }
        }

        private void ConfigureHudTextLayout()
        {
            ConfigureHudLabel(hullText, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -16f), new Vector2(520f, 40f), 26f, TextAlignmentOptions.MidlineLeft);
            ConfigureHudLabel(waveText, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -58f), new Vector2(420f, 36f), 22f, TextAlignmentOptions.MidlineLeft);
            ConfigureHudLabel(statsText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(620f, 40f), 24f, TextAlignmentOptions.Center);
            ConfigureHudLabel(scoreText, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -16f), new Vector2(480f, 40f), 26f, TextAlignmentOptions.MidlineRight);
            ConfigureHudLabel(comboText, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -58f), new Vector2(480f, 36f), 22f, TextAlignmentOptions.MidlineRight);
            ConfigureHudLabel(chargeText, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 24f), new Vector2(620f, 40f), 24f, TextAlignmentOptions.MidlineLeft);
        }

        private static void ConfigureHudLabel(TMP_Text label, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions alignment)
        {
            if (label == null) return;

            var rt = label.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            label.fontSize = fontSize;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void OnEnable()
        {
            ScoreTracker.OnScoreChanged += HandleScoreChanged;
            ScoreTracker.OnComboChanged += HandleComboChanged;
            ScoreTracker.OnStatsChanged += HandleStatsChanged;
            GameManager.OnHullChanged += HandleHullChanged;
            WaveDirector.OnWaveStarted += HandleWaveStarted;
            WaveDirector.OnWaveCleared += HandleWaveCleared;
            ChargeMeter.OnChargeChanged += HandleChargeMeterEvent;
            EnemyShip.OnReachedBase += HandleReachedBase;
        }

        private void OnDisable()
        {
            ScoreTracker.OnScoreChanged -= HandleScoreChanged;
            ScoreTracker.OnComboChanged -= HandleComboChanged;
            ScoreTracker.OnStatsChanged -= HandleStatsChanged;
            GameManager.OnHullChanged -= HandleHullChanged;
            WaveDirector.OnWaveStarted -= HandleWaveStarted;
            WaveDirector.OnWaveCleared -= HandleWaveCleared;
            ChargeMeter.OnChargeChanged -= HandleChargeMeterEvent;
            EnemyShip.OnReachedBase -= HandleReachedBase;
        }

        private void Update()
        {
            UpdateHudVisibility();

            if (_breachBannerTimer > 0f)
            {
                _breachBannerTimer -= Time.deltaTime;
                if (_breachBannerTimer <= 0f && _breachBannerText != null)
                {
                    _breachBannerText.gameObject.SetActive(false);
                }
            }

            if (_waveBannerTimer > 0f)
            {
                _waveBannerTimer -= Time.deltaTime;
                if (_waveBannerTimer <= 0f && _waveBannerText != null)
                {
                    _waveBannerText.gameObject.SetActive(false);
                }
            }
        }

        private void UpdateHudVisibility()
        {
            bool shouldShow = GameManager.Instance == null || GameManager.Instance.CurrentState != GameFlowState.Menu;
            if (shouldShow == _hudVisible)
                return;

            SetHudVisible(shouldShow);
        }

        private void SetHudVisible(bool visible)
        {
            _hudVisible = visible;
            if (_topBar != null) _topBar.SetActive(visible);
            if (scoreText != null) scoreText.gameObject.SetActive(visible);
            if (comboText != null) comboText.gameObject.SetActive(visible);
            if (hullText != null) hullText.gameObject.SetActive(visible);
            if (waveText != null) waveText.gameObject.SetActive(visible);
            if (statsText != null) statsText.gameObject.SetActive(visible);
            if (chargeText != null) chargeText.gameObject.SetActive(visible);
        }

        private void HandleReachedBase(int damage)
        {
            if (_breachBannerText != null)
            {
                int currentHull = GameManager.Instance != null ? GameManager.Instance.CurrentHull : 7;
                int maxHull = GameManager.Instance != null ? GameManager.Instance.MaxHull : 8;

                string criticalWarning = currentHull <= 2 ? " -- [CRITICAL DAMAGE!]" : string.Empty;
                string lifeUnit = damage == 1 ? "LIFE" : "LIVES";
                _breachBannerText.text = $"<color=#FF3366><b>[!] BASE BREACH! -{damage} {lifeUnit}  [{currentHull}/{maxHull} REMAINING]{criticalWarning} [!]</b></color>";
                _breachBannerText.gameObject.SetActive(true);
                _breachBannerTimer = 2.4f;
            }
        }

        private void Start()
        {
            if (transform.localScale == Vector3.zero)
            {
                transform.localScale = Vector3.one;
            }

            int initialScore = ScoreTracker.Instance != null ? ScoreTracker.Instance.Score : 0;
            int initialCombo = ScoreTracker.Instance != null ? ScoreTracker.Instance.ComboMultiplier : 1;
            int initialHull = GameManager.Instance != null ? GameManager.Instance.CurrentHull : 8;
            int initialWave = WaveDirector.Instance != null && WaveDirector.Instance.CurrentWave != null
                ? WaveDirector.Instance.CurrentWave.WaveNumber
                : 1;
            float initialAcc = ScoreTracker.Instance != null ? ScoreTracker.Instance.Accuracy : 0f;

            HandleScoreChanged(initialScore);
            HandleComboChanged(initialCombo);
            HandleHullChanged(initialHull);
            if (waveText != null)
            {
                waveText.text = FormatWaveVisual(initialWave);
            }
            HandleStatsChanged(0f, initialAcc);
            HandleChargeChanged(0, false);

            bool showImmediately = GameManager.Instance == null || GameManager.Instance.CurrentState != GameFlowState.Menu;
            SetHudVisible(showImmediately);
        }

        private void HandleScoreChanged(int score)
        {
            if (scoreText != null)
            {
                scoreText.text = FormatScoreVisual(score);
            }
        }

        private void HandleComboChanged(int combo)
        {
            if (comboText != null)
            {
                comboText.text = FormatComboVisual(combo);
            }
        }

        private void HandleHullChanged(int currentHull)
        {
            int maxHull = GameManager.Instance != null ? GameManager.Instance.MaxHull : 8;
            if (hullText != null)
            {
                hullText.text = FormatHullVisual(currentHull, maxHull);
            }
        }

        private void HandleWaveStarted(int waveNumber)
        {
            if (waveText != null)
            {
                waveText.text = FormatWaveVisual(waveNumber);
            }

            if (_waveBannerText != null)
            {
                _waveBannerText.text = FormatWaveTransitionVisual(waveNumber, isStarting: true);
                _waveBannerText.gameObject.SetActive(true);
                _waveBannerTimer = Mathf.Max(0f, waveStartBannerDuration);
            }
        }

        private void HandleWaveCleared()
        {
            WaveData currentWave = WaveDirector.Instance != null ? WaveDirector.Instance.CurrentWave : null;
            if (_waveBannerText == null || currentWave == null)
            {
                return;
            }

            _waveBannerText.text = FormatWaveTransitionVisual(currentWave.WaveNumber, isStarting: false);
            _waveBannerText.gameObject.SetActive(true);
            _waveBannerTimer = 0f;
        }

        private void HandleStatsChanged(float wpm, float accuracy)
        {
            if (statsText != null)
            {
                statsText.text = FormatStatsVisual(wpm, accuracy);
            }
        }

        public void HandleChargeChanged(int charge, bool isCharged)
        {
            if (chargeText != null)
            {
                chargeText.text = FormatChargeVisual(charge, isCharged);
            }
        }

        private void HandleChargeMeterEvent(int charge)
        {
            bool isCharged = charge >= ChargeLogic.MaxCharge;
            HandleChargeChanged(charge, isCharged);
        }
    }
}
