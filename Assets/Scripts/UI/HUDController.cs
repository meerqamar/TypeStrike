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

        private TextMeshProUGUI _breachBannerText;
        private float _breachBannerTimer;
        private TextMeshProUGUI _waveBannerText;
        private float _waveBannerTimer;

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
            return $"<color=#88CCFF>HULL:</color> <color={pipColor}>{activePips}</color><color=#445566>{lostPips}</color> ({safeCurrent}/{max})";
        }

        public static string FormatChargeVisual(int charge, bool isCharged)
        {
            if (isCharged || charge >= 100)
            {
                return "<color=#FFAA00><b>⚡ CHARGE [READY] — PRESS [SPACE] ⚡</b></color>";
            }

            int filled = Mathf.Clamp(charge / 10, 0, 10);
            int empty = 10 - filled;
            string bar = $"<color=#00FFFF>{new string('■', filled)}</color><color=#223344>{new string('■', empty)}</color>";
            return $"<color=#88CCFF>CHARGE:</color> [ {bar} ] <color=#FFFFFF><b>{charge}%</b></color>";
        }

        public static string FormatComboVisual(int combo)
        {
            if (combo <= 1) return string.Empty;
            if (combo >= 5) return "<color=#FF3355><b>⚡ MAX COMBO x5 ⚡</b></color>";
            return $"<color=#FFAA00><b>🔥 COMBO x{combo}</b></color>";
        }

        public static string FormatScoreVisual(int score) =>
            $"<color=#88CCFF>SCORE:</color> <color=#FFFFFF><b>{Math.Max(0, score):D5}</b></color>";

        public static string FormatWaveVisual(int wave) =>
            $"<color=#88CCFF>SECTOR:</color> <color=#00FFFF><b>0{Math.Max(1, wave)}</b></color>";

        public static string FormatStatsVisual(float wpm, float acc) =>
            $"<color=#88CCFF>SPEED:</color> <b>{Mathf.RoundToInt(Math.Max(0, wpm))} WPM</b>  <color=#88CCFF>ACC:</color> <b>{Mathf.RoundToInt(Mathf.Clamp(acc, 0f, 100f))}%</b>";

        #endregion

        private void Awake()
        {
            // Ensure Canvas is never scaled to zero
            transform.localScale = Vector3.one;
            EnsureHUDFrame();
        }

        private void EnsureHUDFrame()
        {
            // Create a modern translucent sci-fi top bar if not already present
            if (transform.Find("HUD_TopBar") == null)
            {
                var topBar = new GameObject("HUD_TopBar", typeof(RectTransform));
                topBar.transform.SetParent(transform, false);
                topBar.transform.SetAsFirstSibling(); // Render behind HUD text

                var rt = topBar.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(0f, 100f);

                var img = topBar.AddComponent<Image>();
                img.color = new Color(0.04f, 0.07f, 0.14f, 0.82f); // Deep translucent navy

                // Accent cyan bottom border line
                var border = new GameObject("AccentLine", typeof(RectTransform));
                border.transform.SetParent(topBar.transform, false);
                var borderRt = border.GetComponent<RectTransform>();
                borderRt.anchorMin = new Vector2(0f, 0f);
                borderRt.anchorMax = new Vector2(1f, 0f);
                borderRt.pivot = new Vector2(0.5f, 0f);
                borderRt.anchoredPosition = Vector2.zero;
                borderRt.sizeDelta = new Vector2(0f, 2.5f);

                var borderImg = border.AddComponent<Image>();
                borderImg.color = new Color(0f, 0.85f, 1f, 0.45f); // Glowing cyan divider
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
                rt.anchoredPosition = new Vector2(0f, -108f);
                rt.sizeDelta = new Vector2(900f, 50f);

                _breachBannerText = bannerGO.GetComponent<TextMeshProUGUI>();
                _breachBannerText.fontSize = 24;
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
                rt.anchorMin = new Vector2(0.5f, 0.65f);
                rt.anchorMax = new Vector2(0.5f, 0.65f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(1000f, 80f);

                _waveBannerText = bannerGO.GetComponent<TextMeshProUGUI>();
                _waveBannerText.fontSize = 32;
                _waveBannerText.fontStyle = FontStyles.Bold;
                _waveBannerText.alignment = TextAlignmentOptions.Center;
                bannerGO.SetActive(false);
            }
            else
            {
                _waveBannerText = waveBanner.GetComponent<TextMeshProUGUI>();
            }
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

        private void HandleReachedBase(int damage)
        {
            if (_breachBannerText != null)
            {
                int currentHull = GameManager.Instance != null ? GameManager.Instance.CurrentHull : 7;
                int maxHull = GameManager.Instance != null ? GameManager.Instance.MaxHull : 8;

                string criticalWarning = currentHull <= 2 ? " -- [CRITICAL DAMAGE!]" : string.Empty;
                _breachBannerText.text = $"<color=#FF2244><b>[!] BASE BREACH! -{damage} HULL  [{currentHull}/{maxHull} REMAINING]{criticalWarning} [!]</b></color>";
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

            HandleScoreChanged(initialScore);
            HandleComboChanged(initialCombo);
            HandleHullChanged(initialHull);
            if (waveText != null)
            {
                waveText.text = FormatWaveVisual(initialWave);
            }
            HandleStatsChanged(0f, 100f);
            HandleChargeChanged(0, false);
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
