using System;
using System.Collections.Generic;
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
    /// Renders high-contrast Cosmic Space-Arcade HUD pills, animated graphical progress bars,
    /// visual life pips, damage vignette pulse, and smooth fading toast banners.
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
        private GameObject _leftHudPill;
        private GameObject _centerHudPill;
        private GameObject _rightHudPill;
        private GameObject _chargePill;
        private Image _chargePillFill;
        private Image _chargePillBorder;
        private RectTransform _chargeBarFillRect;
        private Image _chargeBarFillImage;
        private float _targetChargeNorm;
        private float _displayChargeNorm;
        private bool _isChargeReady;

        private Image _damageFlashOverlay;
        private float _damageFlashAlpha;

        private GameObject _breachBannerRoot;
        private Image _breachBannerFill;
        private Image _breachBannerBorder;
        private CanvasGroup _breachBannerGroup;
        private TextMeshProUGUI _breachBannerText;
        private float _breachBannerTimer;

        private GameObject _waveBannerRoot;
        private CanvasGroup _waveBannerGroup;
        private TextMeshProUGUI _waveBannerText;
        private float _waveBannerTimer;
        private bool _waveBannerPersistent;

        private Image[] _lifePips;
        private TMP_FontAsset _displayFont;
        private TMP_FontAsset _uiFont;
        private bool _hudVisible = true;
        private Sprite _pillFillSprite;
        private Sprite _pillOutlineSprite;
        private readonly List<Texture2D> _generatedTextures = new List<Texture2D>();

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
                ? $"<color=#38E8FF><b>WAVE 0{Math.Max(1, waveNumber)}</b></color>"
                : $"<color=#5CE6A0><b>WAVE 0{Math.Max(1, waveNumber)} CLEAR</b></color>";

        public static string FormatStats(float wpm, float accuracy) =>
            $"WPM: {Mathf.RoundToInt(Math.Max(0, wpm))} | ACC: {Mathf.RoundToInt(Mathf.Clamp(accuracy, 0f, 100f))}%";

        public static string FormatCharge(int charge, bool isCharged) =>
            isCharged ? "CHARGE: [READY] (SPACE)" : $"CHARGE: {Mathf.Clamp(charge, 0, 100)}%";

        #endregion

        #region Rich Visual Formatting

        public static string FormatHullVisual(int current, int max)
        {
            int safeCurrent = Mathf.Clamp(current, 0, max);
            string numColor = safeCurrent <= 2 ? "#FF4D79" : (safeCurrent <= 4 ? "#FFD166" : "#5CE6A0");
            return $"<color=#B8B0FF>LIVES</color>  <color={numColor}><b>{safeCurrent}/{max}</b></color>";
        }

        public static string FormatChargeVisual(int charge, bool isCharged)
        {
            if (isCharged || charge >= 100)
            {
                return "<color=#FFD166><b>BURST READY</b></color>   <color=#9E95D6>|</color>   <color=#FFFFFF><b>SPACE</b></color>";
            }

            int clamped = Mathf.Clamp(charge, 0, 100);
            return $"<color=#B8B0FF>CHARGE</color>   <color=#FFFFFF><b>{clamped}%</b></color>";
        }

        public static string FormatComboVisual(int combo)
        {
            if (combo <= 1) return string.Empty;
            if (combo >= 5) return "<color=#FF4D8D><b>MAX x5</b></color>";
            return $"<color=#FFD166><b>x{combo} COMBO</b></color>";
        }

        public static string FormatScoreVisual(int score) =>
            $"<color=#B8B0FF>SCORE</color>   <color=#FFFFFF><b>{Math.Max(0, score):D5}</b></color>";

        public static string FormatWaveVisual(int wave) =>
            $"<color=#B8B0FF>WAVE</color>   <color=#38E8FF><b>0{Math.Max(1, wave)}</b></color>";

        public static string FormatStatsVisual(float wpm, float acc) =>
            $"<color=#B8B0FF>SPEED</color>   <color=#FFFFFF><b>{Mathf.RoundToInt(Math.Max(0, wpm))} WPM</b></color>     <color=#B8B0FF>ACC</color>   <color=#FFFFFF><b>{Mathf.RoundToInt(Math.Clamp(acc, 0f, 100f))}%</b></color>";

        #endregion

        private void Awake()
        {
            // Ensure Canvas is never scaled to zero
            transform.localScale = Vector3.one;
            EnsureHUDFrame();
            ConfigureHudTextLayout();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _generatedTextures.Count; i++)
            {
                if (_generatedTextures[i] != null)
                {
                    Destroy(_generatedTextures[i]);
                }
            }
            _generatedTextures.Clear();
        }

        private void EnsureHUDFrame()
        {
            // 0. Subtle Damage Vignette Flash Overlay (behind everything else, raycastTarget = false)
            if (transform.Find("HUD_DamageFlash") == null)
            {
                var flashGO = new GameObject("HUD_DamageFlash", typeof(RectTransform));
                flashGO.transform.SetParent(transform, false);
                flashGO.transform.SetAsFirstSibling();

                var rt = flashGO.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                _damageFlashOverlay = flashGO.AddComponent<Image>();
                _damageFlashOverlay.color = new Color(1f, 0.16f, 0.34f, 0f);
                _damageFlashOverlay.raycastTarget = false;
            }

            // 1. Three Floating Cosmic Glass Pills across Top Edge (leaves battlefield open & spacious!)
            var existingBar = transform.Find("HUD_TopBar");
            if (existingBar != null)
            {
                existingBar.gameObject.SetActive(false);
            }

            Color pillFill = new Color(0.07f, 0.04f, 0.22f, 0.86f);
            Color pillBorder = new Color(0.35f, 0.78f, 1f, 0.42f);

            if (transform.Find("HUD_LeftPill") == null)
            {
                _leftHudPill = CreateToastPill(
                    "HUD_LeftPill",
                    new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(28f, -18f), new Vector2(400f, 86f),
                    pillFill, pillBorder, out _, out _
                );
                _leftHudPill.transform.SetAsFirstSibling();

                // 8 Real Graphical Rounded Life Bars (right side of top row inside Left Pill)
                _lifePips = new Image[HullTracker.MaxHull];
                for (int i = 0; i < HullTracker.MaxHull; i++)
                {
                    var pipGO = new GameObject($"LifePip_{i}", typeof(RectTransform));
                    pipGO.transform.SetParent(_leftHudPill.transform, false);
                    var prt = pipGO.GetComponent<RectTransform>();
                    prt.anchorMin = new Vector2(0f, 1f);
                    prt.anchorMax = new Vector2(0f, 1f);
                    prt.pivot = new Vector2(0f, 1f);
                    prt.anchoredPosition = new Vector2(182f + i * 24f, -17f);
                    prt.sizeDelta = new Vector2(18f, 16f);

                    var pImg = pipGO.AddComponent<Image>();
                    pImg.sprite = GetPillFillSprite();
                    pImg.type = Image.Type.Sliced;
                    pImg.color = new Color(0.36f, 0.90f, 0.63f, 1f);
                    pImg.raycastTarget = false;
                    _lifePips[i] = pImg;
                }
            }
            else
            {
                _leftHudPill = transform.Find("HUD_LeftPill").gameObject;
            }

            if (transform.Find("HUD_CenterPill") == null)
            {
                _centerHudPill = CreateToastPill(
                    "HUD_CenterPill",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -18f), new Vector2(400f, 52f),
                    pillFill, pillBorder, out _, out _
                );
                _centerHudPill.transform.SetAsFirstSibling();
            }
            else
            {
                _centerHudPill = transform.Find("HUD_CenterPill").gameObject;
            }

            if (transform.Find("HUD_RightPill") == null)
            {
                _rightHudPill = CreateToastPill(
                    "HUD_RightPill",
                    new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-28f, -18f), new Vector2(310f, 86f),
                    pillFill, pillBorder, out _, out _
                );
                _rightHudPill.transform.SetAsFirstSibling();
            }
            else
            {
                _rightHudPill = transform.Find("HUD_RightPill").gameObject;
            }

            // 2. Rounded Glass Pill + Real Graphical Progress Bar for Bottom-Left Charge
            var existingChargePill = transform.Find("HUD_ChargePill");
            if (existingChargePill == null)
            {
                _chargePill = CreateToastPill(
                    "HUD_ChargePill",
                    new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(28f, 22f), new Vector2(330f, 58f),
                    new Color(0.08f, 0.05f, 0.22f, 0.90f),
                    new Color(0.30f, 0.85f, 1f, 0.45f),
                    out _chargePillFill,
                    out _chargePillBorder
                );
                _chargePill.transform.SetAsFirstSibling();

                // Sleek Horizontal Progress Track inside bottom of pill
                var trackGO = new GameObject("ChargeBarTrack", typeof(RectTransform));
                trackGO.transform.SetParent(_chargePill.transform, false);
                var trackRt = trackGO.GetComponent<RectTransform>();
                trackRt.anchorMin = new Vector2(0f, 0f);
                trackRt.anchorMax = new Vector2(1f, 0f);
                trackRt.pivot = new Vector2(0.5f, 0f);
                trackRt.anchoredPosition = new Vector2(0f, 10f);
                trackRt.sizeDelta = new Vector2(-36f, 8f);

                var trackImg = trackGO.AddComponent<Image>();
                trackImg.sprite = GetPillFillSprite();
                trackImg.type = Image.Type.Sliced;
                trackImg.color = new Color(0.16f, 0.13f, 0.38f, 0.95f);
                trackImg.raycastTarget = false;

                var fillGO = new GameObject("ChargeBarFill", typeof(RectTransform));
                fillGO.transform.SetParent(trackGO.transform, false);
                _chargeBarFillRect = fillGO.GetComponent<RectTransform>();
                _chargeBarFillRect.anchorMin = new Vector2(0f, 0f);
                _chargeBarFillRect.anchorMax = new Vector2(0f, 1f);
                _chargeBarFillRect.offsetMin = Vector2.zero;
                _chargeBarFillRect.offsetMax = Vector2.zero;

                _chargeBarFillImage = fillGO.AddComponent<Image>();
                _chargeBarFillImage.sprite = GetPillFillSprite();
                _chargeBarFillImage.type = Image.Type.Sliced;
                _chargeBarFillImage.color = new Color(0.30f, 0.91f, 1f, 1f);
                _chargeBarFillImage.raycastTarget = false;
            }
            else
            {
                _chargePill = existingChargePill.gameObject;
                _chargePillFill = _chargePill.GetComponent<Image>();
            }

            // 3. Rounded Alert Toast Banner (Base Breaches, Friendly Fire, Ally Docked)
            var existingBreach = transform.Find("HUD_BreachBanner");
            if (existingBreach == null)
            {
                _breachBannerRoot = CreateToastPill(
                    "HUD_BreachBanner",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -86f), new Vector2(420f, 44f),
                    new Color(0.28f, 0.05f, 0.14f, 0.94f),
                    new Color(1f, 0.30f, 0.48f, 0.85f),
                    out _breachBannerFill, out _breachBannerBorder
                );
                _breachBannerGroup = _breachBannerRoot.AddComponent<CanvasGroup>();
                _breachBannerGroup.alpha = 0f;
                _breachBannerText = CreatePillText(_breachBannerRoot.transform, "BreachText", 19f, isDisplay: true);
                _breachBannerRoot.SetActive(false);
            }
            else
            {
                _breachBannerRoot = existingBreach.gameObject;
                _breachBannerGroup = _breachBannerRoot.GetComponent<CanvasGroup>();
                if (_breachBannerGroup == null) _breachBannerGroup = _breachBannerRoot.AddComponent<CanvasGroup>();
                _breachBannerText = _breachBannerRoot.GetComponentInChildren<TextMeshProUGUI>();
            }

            // 4. Rounded Cosmic Toast Banner for Wave Transitions
            var existingWave = transform.Find("HUD_WaveBanner");
            if (existingWave == null)
            {
                _waveBannerRoot = CreateToastPill(
                    "HUD_WaveBanner",
                    new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(360f, 56f),
                    new Color(0.07f, 0.04f, 0.22f, 0.92f),
                    new Color(0.22f, 0.91f, 1f, 0.70f),
                    out _, out _
                );
                _waveBannerGroup = _waveBannerRoot.AddComponent<CanvasGroup>();
                _waveBannerGroup.alpha = 0f;
                _waveBannerText = CreatePillText(_waveBannerRoot.transform, "WaveBannerText", 28f, isDisplay: true);
                _waveBannerRoot.SetActive(false);
            }
            else
            {
                _waveBannerRoot = existingWave.gameObject;
                _waveBannerGroup = _waveBannerRoot.GetComponent<CanvasGroup>();
                if (_waveBannerGroup == null) _waveBannerGroup = _waveBannerRoot.AddComponent<CanvasGroup>();
                _waveBannerText = _waveBannerRoot.GetComponentInChildren<TextMeshProUGUI>();
            }
        }

        private void ConfigureHudTextLayout()
        {
            ConfigureHudLabel(hullText, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -26f), new Vector2(150f, 34f), 22f, TextAlignmentOptions.MidlineLeft, isDisplay: true);
            ConfigureHudLabel(waveText, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -62f), new Vector2(360f, 30f), 18f, TextAlignmentOptions.MidlineLeft, isDisplay: false);
            ConfigureHudLabel(statsText, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(380f, 38f), 19f, TextAlignmentOptions.Center, isDisplay: false);
            ConfigureHudLabel(scoreText, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -26f), new Vector2(270f, 34f), 24f, TextAlignmentOptions.MidlineRight, isDisplay: true);
            ConfigureHudLabel(comboText, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -62f), new Vector2(270f, 30f), 18f, TextAlignmentOptions.MidlineRight, isDisplay: true);
            ConfigureHudLabel(chargeText, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 44f), new Vector2(330f, 30f), 17f, TextAlignmentOptions.Center, isDisplay: true);
        }

        private void ConfigureHudLabel(TMP_Text label, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions alignment, bool isDisplay)
        {
            if (label == null) return;

            var rt = label.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            ApplyHudFont(label, isDisplay);
            label.fontSize = fontSize;
            label.characterSpacing = isDisplay ? 1.8f : 1.0f;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void ApplyHudFont(TMP_Text tmp, bool isDisplay)
        {
            if (tmp == null) return;
            if (_displayFont == null)
            {
                _displayFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Oswald Bold SDF");
            }
            if (_uiFont == null)
            {
                _uiFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF");
            }

            var target = isDisplay ? (_displayFont != null ? _displayFont : _uiFont) : _uiFont;
            if (target != null)
            {
                tmp.font = target;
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
            EscortPod.OnAllyDestroyed += HandleAllyDestroyed;
            EscortPod.OnPodDocked += HandlePodDocked;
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
            EscortPod.OnAllyDestroyed -= HandleAllyDestroyed;
            EscortPod.OnPodDocked -= HandlePodDocked;
        }

        private void Update()
        {
            UpdateHudVisibility();
            UpdateChargeBarVisual();
            UpdateDamageFlash();
            EaseLabelScale(scoreText);
            EaseLabelScale(comboText);
            UpdateToastBanner(ref _breachBannerTimer, _breachBannerRoot, _breachBannerGroup, persistent: false);
            UpdateToastBanner(ref _waveBannerTimer, _waveBannerRoot, _waveBannerGroup, persistent: _waveBannerPersistent);
        }

        private static void EaseLabelScale(TMP_Text label)
        {
            if (label != null && label.rectTransform.localScale.x > 1.001f)
            {
                float s = Mathf.MoveTowards(label.rectTransform.localScale.x, 1f, Time.deltaTime * 2.4f);
                label.rectTransform.localScale = new Vector3(s, s, 1f);
            }
        }

        private void UpdateChargeBarVisual()
        {
            if (_chargeBarFillRect == null) return;

            _displayChargeNorm = Mathf.Lerp(_displayChargeNorm, _targetChargeNorm, Time.deltaTime * 10f);
            _chargeBarFillRect.anchorMax = new Vector2(Mathf.Clamp01(_displayChargeNorm), 1f);

            if (_isChargeReady && _chargeBarFillImage != null)
            {
                float pulse = 0.78f + 0.22f * Mathf.Sin(Time.time * 5.0f);
                _chargeBarFillImage.color = new Color(1f, 0.82f, 0.40f, pulse);
            }
        }

        private void UpdateDamageFlash()
        {
            if (_damageFlashOverlay == null || _damageFlashAlpha <= 0.001f)
                return;

            _damageFlashAlpha = Mathf.MoveTowards(_damageFlashAlpha, 0f, Time.deltaTime * 0.55f);
            _damageFlashOverlay.color = new Color(1f, 0.16f, 0.34f, _damageFlashAlpha);
        }

        private static void UpdateToastBanner(ref float timer, GameObject root, CanvasGroup group, bool persistent)
        {
            if (root == null || !root.activeSelf)
                return;

            if (persistent)
            {
                if (group != null)
                {
                    group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.deltaTime * 7f);
                }
                return;
            }

            if (timer > 0f)
            {
                timer -= Time.deltaTime;
                if (group != null)
                {
                    group.alpha = timer < 0.45f
                        ? Mathf.Clamp01(timer / 0.45f)
                        : Mathf.MoveTowards(group.alpha, 1f, Time.deltaTime * 8f);
                }

                if (timer <= 0f)
                {
                    root.SetActive(false);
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
            if (_topBar != null) _topBar.SetActive(false);
            if (_leftHudPill != null) _leftHudPill.SetActive(visible);
            if (_centerHudPill != null) _centerHudPill.SetActive(visible);
            if (_rightHudPill != null) _rightHudPill.SetActive(visible);
            if (_chargePill != null) _chargePill.SetActive(visible);
            if (scoreText != null) scoreText.gameObject.SetActive(visible);
            if (comboText != null) comboText.gameObject.SetActive(visible);
            if (hullText != null) hullText.gameObject.SetActive(visible);
            if (waveText != null) waveText.gameObject.SetActive(visible);
            if (statsText != null) statsText.gameObject.SetActive(visible);
            if (chargeText != null) chargeText.gameObject.SetActive(visible);
        }

        private void HandleReachedBase(int damage)
        {
            _damageFlashAlpha = 0.22f;

            int currentLives = GameManager.Instance != null ? GameManager.Instance.CurrentHull : 7;
            string lifeWord = damage == 1 ? "LIFE" : "LIVES";
            string headline = currentLives <= 1 ? "FINAL LIFE" : (currentLives <= 2 ? "LOW LIVES" : "DEFENSE BREACHED");

            ShowAlertToast(
                $"<color=#FF6B8A><b>{headline}</b></color>   <color=#9E6A7C>|</color>   <color=#FFFFFF><b>-{damage} {lifeWord}</b></color>",
                new Color(0.28f, 0.05f, 0.14f, 0.94f),
                new Color(1f, 0.30f, 0.48f, 0.85f),
                2.2f
            );
        }

        private void HandleAllyDestroyed()
        {
            _damageFlashAlpha = 0.20f;
            ShowAlertToast(
                "<color=#FFD166><b>ALLY DESTROYED</b></color>   <color=#9E8A5C>|</color>   <color=#FF6B8A><b>-1 LIFE</b></color>",
                new Color(0.26f, 0.10f, 0.06f, 0.94f),
                new Color(1f, 0.56f, 0.26f, 0.85f),
                2.2f
            );
        }

        private void HandlePodDocked()
        {
            ShowAlertToast(
                "<color=#5CE6A0><b>ALLY DOCKED</b></color>   <color=#4B8F74>|</color>   <color=#FFFFFF><b>+30% CHARGE</b></color>",
                new Color(0.05f, 0.22f, 0.16f, 0.94f),
                new Color(0.36f, 0.90f, 0.63f, 0.85f),
                2.0f
            );
        }

        private void ShowAlertToast(string message, Color fill, Color border, float duration)
        {
            if (_breachBannerText == null || _breachBannerRoot == null) return;

            if (_breachBannerFill != null) _breachBannerFill.color = fill;
            if (_breachBannerBorder != null) _breachBannerBorder.color = border;
            _breachBannerText.text = message;
            _breachBannerRoot.SetActive(true);
            if (_breachBannerGroup != null) _breachBannerGroup.alpha = 0f;
            _breachBannerTimer = duration;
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
                if (score > 0) scoreText.rectTransform.localScale = Vector3.one * 1.10f;
            }
        }

        private void HandleComboChanged(int combo)
        {
            if (comboText != null)
            {
                comboText.text = FormatComboVisual(combo);
                if (combo > 1) comboText.rectTransform.localScale = Vector3.one * 1.18f;
            }
        }

        private void HandleHullChanged(int currentHull)
        {
            int maxHull = GameManager.Instance != null ? GameManager.Instance.MaxHull : 8;
            if (hullText != null)
            {
                hullText.text = FormatHullVisual(currentHull, maxHull);
            }

            if (_lifePips != null)
            {
                Color activeColor = currentHull <= 2
                    ? new Color(1f, 0.30f, 0.47f, 1f)
                    : (currentHull <= 4 ? new Color(1f, 0.82f, 0.40f, 1f) : new Color(0.36f, 0.90f, 0.63f, 1f));
                Color emptyColor = new Color(0.18f, 0.15f, 0.38f, 0.70f);

                for (int i = 0; i < _lifePips.Length; i++)
                {
                    if (_lifePips[i] != null)
                    {
                        _lifePips[i].color = i < currentHull ? activeColor : emptyColor;
                    }
                }
            }
        }

        private void HandleWaveStarted(int waveNumber)
        {
            if (waveText != null)
            {
                waveText.text = FormatWaveVisual(waveNumber);
            }

            if (_waveBannerText != null && _waveBannerRoot != null)
            {
                _waveBannerPersistent = false;
                _waveBannerText.text = FormatWaveTransitionVisual(waveNumber, isStarting: true);
                _waveBannerRoot.SetActive(true);
                if (_waveBannerGroup != null) _waveBannerGroup.alpha = 0f;
                _waveBannerTimer = Mathf.Max(0.5f, waveStartBannerDuration);
            }
        }

        private void HandleWaveCleared()
        {
            WaveData currentWave = WaveDirector.Instance != null ? WaveDirector.Instance.CurrentWave : null;
            if (_waveBannerText == null || _waveBannerRoot == null || currentWave == null)
            {
                return;
            }

            _waveBannerPersistent = true;
            _waveBannerText.text = FormatWaveTransitionVisual(currentWave.WaveNumber, isStarting: false);
            _waveBannerRoot.SetActive(true);
            if (_waveBannerGroup != null) _waveBannerGroup.alpha = 0f;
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

            _targetChargeNorm = Mathf.Clamp01(charge / 100f);
            _isChargeReady = isCharged || charge >= ChargeLogic.MaxCharge;

            if (_chargePillFill != null)
            {
                _chargePillFill.color = _isChargeReady
                    ? new Color(0.24f, 0.16f, 0.04f, 0.92f)
                    : new Color(0.08f, 0.05f, 0.22f, 0.90f);
            }
            if (_chargePillBorder != null)
            {
                _chargePillBorder.color = _isChargeReady
                    ? new Color(1f, 0.82f, 0.40f, 0.92f)
                    : new Color(0.30f, 0.85f, 1f, 0.45f);
            }
            if (_chargeBarFillImage != null && !_isChargeReady)
            {
                _chargeBarFillImage.color = new Color(0.30f, 0.91f, 1f, 1f);
            }
        }

        private void HandleChargeMeterEvent(int charge)
        {
            bool isCharged = charge >= ChargeLogic.MaxCharge;
            HandleChargeChanged(charge, isCharged);
        }

        #region Procedural Rounded Pill Helpers

        private GameObject CreateToastPill(
            string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
            Color fillColor, Color borderColor, out Image fillImg, out Image borderImg)
        {
            var pill = new GameObject(name, typeof(RectTransform));
            pill.transform.SetParent(transform, false);

            var rt = pill.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            fillImg = pill.AddComponent<Image>();
            fillImg.sprite = GetPillFillSprite();
            fillImg.type = Image.Type.Sliced;
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;

            var borderGO = new GameObject("Border", typeof(RectTransform));
            borderGO.transform.SetParent(pill.transform, false);
            var brt = borderGO.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;

            borderImg = borderGO.AddComponent<Image>();
            borderImg.sprite = GetPillOutlineSprite();
            borderImg.type = Image.Type.Sliced;
            borderImg.color = borderColor;
            borderImg.raycastTarget = false;

            return pill;
        }

        private TextMeshProUGUI CreatePillText(Transform parent, string name, float fontSize, bool isDisplay = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(18f, 4f);
            rt.offsetMax = new Vector2(-18f, -4f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            ApplyHudFont(tmp, isDisplay);
            tmp.fontSize = fontSize;
            tmp.characterSpacing = isDisplay ? 2f : 1f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            return tmp;
        }

        private Sprite GetPillFillSprite()
        {
            if (_pillFillSprite != null) return _pillFillSprite;
            _pillFillSprite = BuildRoundedSprite(outlineOnly: false);
            return _pillFillSprite;
        }

        private Sprite GetPillOutlineSprite()
        {
            if (_pillOutlineSprite != null) return _pillOutlineSprite;
            _pillOutlineSprite = BuildRoundedSprite(outlineOnly: true);
            return _pillOutlineSprite;
        }

        private Sprite BuildRoundedSprite(bool outlineOnly)
        {
            const int size = 64;
            const float radius = 14f;
            const float thickness = 2.0f;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _generatedTextures.Add(tex);

            float half = (size - 1f) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) - (half - radius);
                    float dy = Mathf.Abs(y - half) - (half - radius);
                    float dist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                                 + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;

                    float alpha = outlineOnly
                        ? Mathf.Clamp01(Mathf.Clamp01(0.5f - dist) - Mathf.Clamp01(0.5f - (dist + thickness)))
                        : Mathf.Clamp01(0.5f - dist);

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            return Sprite.Create(
                tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16)
            );
        }

        #endregion
    }
}
