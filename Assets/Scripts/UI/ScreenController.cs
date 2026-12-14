using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using TypeStrike.Core;
using TypeStrike.Player;
using TypeStrike.Waves;

namespace TypeStrike.UI
{
    /// <summary>
    /// Manages overlay screens and modal panels (Welcome/Menu, F1 Help, Pause, Game Over, Victory).
    /// Styled in a clean Cosmic Space-Arcade aesthetic with procedural gradient skies, glowing planets,
    /// rounded glassmorphism cards, interactive clickable buttons, and keyboard shortcuts.
    /// </summary>
    public class ScreenController : MonoBehaviour
    {
        public static ScreenController Instance { get; private set; }

        [Header("Modal Panels")]
        [SerializeField] private GameObject welcomePanel;
        [SerializeField] private GameObject helpPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject wonPanel;

        private bool _isDebriefVisible;
        private GameFlowState _lastObservedState = GameFlowState.Menu;

        private TextMeshProUGUI _debriefTitleText;
        private TextMeshProUGUI _debriefSubtitleText;
        private TextMeshProUGUI[] _debriefValueTexts;
        private TextMeshProUGUI _launchPromptText;
        private TextMeshProUGUI _debriefPromptText;
        private RectTransform _heroShipRect;
        private Vector2 _heroShipBasePos;

        // Cached procedural UI sprites for crisp rounded corners & cosmic shapes
        private Sprite _gradientSkySprite;
        private Sprite _circleSprite;
        private Sprite _softGlowSprite;
        private Sprite _roundedRectSprite;
        private Sprite _roundedOutlineSprite;
        private readonly List<Texture2D> _generatedTextures = new List<Texture2D>();

        public bool IsWelcomeVisible => welcomePanel != null && welcomePanel.activeSelf;
        public bool IsHelpVisible => helpPanel != null && helpPanel.activeSelf;
        public bool IsPauseVisible => pausePanel != null && pausePanel.activeSelf;
        public bool IsGameOverVisible => gameOverPanel != null && gameOverPanel.activeSelf;
        public bool IsWonVisible => wonPanel != null && wonPanel.activeSelf;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            _lastObservedState = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameFlowState.Menu;
            if (_lastObservedState == GameFlowState.Menu)
            {
                ShowWelcomeScreen();
            }
        }

        private void OnEnable()
        {
            GameManager.OnGameOver += HandleGameOver;
            GameManager.OnGameWon += HandleGameWon;
        }

        private void OnDisable()
        {
            GameManager.OnGameOver -= HandleGameOver;
            GameManager.OnGameWon -= HandleGameWon;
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

        public void ShowWelcomeScreen()
        {
            if (welcomePanel == null)
            {
                CreateRuntimeWelcomePanel();
            }

            if (welcomePanel != null)
            {
                welcomePanel.SetActive(true);
            }
        }

        public void HideWelcomeScreen()
        {
            if (welcomePanel != null)
            {
                welcomePanel.SetActive(false);
            }
        }

        public void LaunchMission()
        {
            HideWelcomeScreen();
            SetHelpPanel(false);
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameFlowState.Menu)
            {
                GameManager.Instance.StartGame();
            }
        }

        public void RestartMission()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Update()
        {
            SyncPauseModalWithGameState();

            // 1. Animate hero showcase and prompt on Welcome screen
            if (welcomePanel != null && welcomePanel.activeSelf)
            {
                if (_heroShipRect != null)
                {
                    float bob = Mathf.Sin(Time.unscaledTime * 1.8f) * 12f;
                    _heroShipRect.anchoredPosition = _heroShipBasePos + new Vector2(0f, bob);
                }

                if (_launchPromptText != null)
                {
                    _launchPromptText.alpha = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 3.5f);
                }

                // Do not launch while Help overlay is open above Welcome screen
                if (!IsHelpVisible && Keyboard.current != null && (
                    Keyboard.current.enterKey.wasPressedThisFrame ||
                    Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
                    Keyboard.current.spaceKey.wasPressedThisFrame))
                {
                    LaunchMission();
                }
            }

            // 2. Game Over / Victory debrief restart shortcut
            if (_isDebriefVisible && Keyboard.current != null)
            {
                if (_debriefPromptText != null)
                {
                    _debriefPromptText.alpha = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 3.5f);
                }

                if (Keyboard.current.enterKey.wasPressedThisFrame ||
                    Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
                    Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    RestartMission();
                }
            }
        }

        private void SyncPauseModalWithGameState()
        {
            if (GameManager.Instance == null) return;

            GameFlowState state = GameManager.Instance.CurrentState;
            if (state == _lastObservedState) return;

            _lastObservedState = state;
            if (state == GameFlowState.Paused)
            {
                if (pausePanel == null)
                {
                    CreateRuntimePausePanel();
                }
                if (pausePanel != null)
                {
                    pausePanel.SetActive(true);
                    pausePanel.transform.SetAsLastSibling();
                }
            }
            else if (pausePanel != null && pausePanel.activeSelf)
            {
                pausePanel.SetActive(false);
            }
        }

        /// <summary>
        /// Toggles the Boolean Protocol Help overlay screen on or off (F1 key).
        /// </summary>
        public void ToggleHelpPanel()
        {
            if (helpPanel == null)
            {
                CreateRuntimeHelpPanel();
            }

            if (helpPanel != null)
            {
                bool newState = !helpPanel.activeSelf;
                helpPanel.SetActive(newState);
                if (newState)
                {
                    helpPanel.transform.SetAsLastSibling();
                }
            }
        }

        public void SetHelpPanel(bool active)
        {
            if (helpPanel != null)
            {
                helpPanel.SetActive(active);
                if (active)
                {
                    helpPanel.transform.SetAsLastSibling();
                }
            }
        }

        public void SetPausePanel(bool active)
        {
            if (active && pausePanel == null)
            {
                CreateRuntimePausePanel();
            }

            if (pausePanel != null)
            {
                pausePanel.SetActive(active);
                if (active)
                {
                    pausePanel.transform.SetAsLastSibling();
                }
            }
        }

        public void SetWonPanel(bool active)
        {
            if (wonPanel != null)
            {
                wonPanel.SetActive(active);
            }
        }

        private void HandleGameOver()
        {
            ShowDebriefModal(isVictory: false);
        }

        private void HandleGameWon()
        {
            ShowDebriefModal(isVictory: true);
        }

        #region Runtime UI Builders (Cosmic Space-Arcade Style)

        private void CreateRuntimeWelcomePanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            welcomePanel = CreateFullScreenContainer("WelcomeModalPanel", canvas.transform);

            // 1. Vibrant Cosmic Sky Gradient Background (inspired by Space Runner UI)
            var skyGO = CreateUIObject("CosmicSky", welcomePanel.transform);
            StretchToParent(skyGO.GetComponent<RectTransform>());
            var skyImg = skyGO.AddComponent<Image>();
            skyImg.sprite = GetGradientSkySprite();
            skyImg.color = Color.white;

            // 2. Cosmic Starfield & Planets Artwork Layer (Open Right Showcase)
            BuildWelcomeCosmicBackdrop(welcomePanel.transform);

            // 3. Top-Right Subtle Edition Badge (Matching clean top-right corner branding)
            var badgeGO = CreateUIObject("EditionBadge", welcomePanel.transform);
            var badgeRt = badgeGO.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(1f, 1f);
            badgeRt.anchorMax = new Vector2(1f, 1f);
            badgeRt.pivot = new Vector2(1f, 1f);
            badgeRt.anchoredPosition = new Vector2(-60f, -42f);
            badgeRt.sizeDelta = new Vector2(420f, 36f);
            var badgeTmp = badgeGO.AddComponent<TextMeshProUGUI>();
            badgeTmp.text = "<color=#D4CCFF><b>TYPESTRIKE</b>  |  COSMIC ARCADE</color>";
            badgeTmp.fontSize = 18;
            badgeTmp.alignment = TextAlignmentOptions.MidlineRight;

            // 4. Left Hero Content Column (Compact 580px height, cleanly centered vertically so nothing clips)
            var leftAnchor = CreateUIObject("HeroContent", welcomePanel.transform);
            var leftRt = leftAnchor.GetComponent<RectTransform>();
            leftRt.anchorMin = new Vector2(0f, 0.5f);
            leftRt.anchorMax = new Vector2(0f, 0.5f);
            leftRt.pivot = new Vector2(0f, 0.5f);
            leftRt.anchoredPosition = new Vector2(96f, 0f);
            leftRt.sizeDelta = new Vector2(680f, 580f);

            // Hero Title: TYPESTRIKE (No subtitle per user request)
            var titleGO = CreateUIObject("HeroTitle", leftAnchor.transform);
            var titleRt = titleGO.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(0f, 1f);
            titleRt.pivot = new Vector2(0f, 1f);
            titleRt.anchoredPosition = Vector2.zero;
            titleRt.sizeDelta = new Vector2(660f, 88f);

            var titleTmp = titleGO.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "TYPESTRIKE";
            titleTmp.fontSize = 68;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.characterSpacing = 8f;
            titleTmp.color = Color.white;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            AddSoftShadow(titleGO, new Color(0.06f, 0.02f, 0.22f, 0.75f), new Vector2(3f, -4f));

            // Concise 2-Line Breathable Hero Description
            var descGO = CreateUIObject("HeroDescription", leftAnchor.transform);
            var descRt = descGO.GetComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0f, 1f);
            descRt.anchorMax = new Vector2(0f, 1f);
            descRt.pivot = new Vector2(0f, 1f);
            descRt.anchoredPosition = new Vector2(2f, -108f);
            descRt.sizeDelta = new Vector2(640f, 90f);

            var descTmp = descGO.AddComponent<TextMeshProUGUI>();
            descTmp.text =
                "Defend the cosmic frontier at warp typing speed.\n" +
                "Lock onto descending raiders across six escalating sectors.";
            descTmp.fontSize = 21;
            descTmp.characterSpacing = 1.4f;
            descTmp.lineSpacing = 18f;
            descTmp.color = new Color(0.92f, 0.90f, 1f, 0.95f);
            descTmp.alignment = TextAlignmentOptions.TopLeft;

            // Clean Rounded Action Buttons Row (generous breathing room)
            CreateRoundedButton(
                leftAnchor.transform, "LaunchButton", "LAUNCH MISSION",
                new Vector2(0f, 1f), new Vector2(0f, -214f), new Vector2(252f, 60f),
                new Color(0.05f, 0.72f, 0.94f, 1f), new Color(0.22f, 0.84f, 1f, 1f), Color.white, 19f,
                LaunchMission
            );

            CreateRoundedButton(
                leftAnchor.transform, "GuideButton", "SHIELD GUIDE (F1)",
                new Vector2(0f, 1f), new Vector2(268f, -214f), new Vector2(222f, 60f),
                new Color(0.14f, 0.09f, 0.38f, 0.90f), new Color(0.24f, 0.17f, 0.55f, 0.98f), new Color(0.94f, 0.93f, 1f, 1f), 17f,
                ToggleHelpPanel, new Color(0.55f, 0.48f, 0.95f, 0.7f)
            );

            CreateRoundedButton(
                leftAnchor.transform, "QuitButton", "QUIT",
                new Vector2(0f, 1f), new Vector2(506f, -214f), new Vector2(124f, 60f),
                new Color(0.12f, 0.07f, 0.30f, 0.88f), new Color(0.75f, 0.18f, 0.36f, 0.95f), new Color(0.90f, 0.88f, 1f, 1f), 17f,
                QuitGame, new Color(0.50f, 0.44f, 0.88f, 0.55f)
            );

            // 5. Clean 3-Row Briefing Card (Properly aligned columns, opaque backdrop, zero star noise)
            var previewCard = CreateRoundedGlassCard(
                leftAnchor.transform, "QuickControlsCard",
                new Vector2(0f, 1f), new Vector2(0f, -310f), new Vector2(630f, 200f),
                new Color(0.07f, 0.04f, 0.22f, 0.94f), new Color(0.45f, 0.58f, 1f, 0.50f)
            );

            var previewRows = CreateUIObject("QuickControlsRows", previewCard.transform);
            StretchToParent(previewRows.GetComponent<RectTransform>(), 18f, 18f);

            var directives = new (string key, string action)[]
            {
                ("TYPE WORDS", "Target raiders & fire laser bolts"),
                ("[SPACE] BURST", "Wipe lower screen at 100% Charge"),
                ("ESCORT PODS", "Protect green allies (+30 Charge)")
            };

            for (int i = 0; i < directives.Length; i++)
            {
                CreateCleanRow(previewRows.transform, i, directives[i].key, directives[i].action, 46f, 54f, out _, 0.34f);
            }

            // 6. Crisp Single-Line Animated Shortcut Hint cleanly inside 580px container
            var promptGO = CreateUIObject("LaunchPromptText", leftAnchor.transform);
            var promptRt = promptGO.GetComponent<RectTransform>();
            promptRt.anchorMin = new Vector2(0f, 1f);
            promptRt.anchorMax = new Vector2(0f, 1f);
            promptRt.pivot = new Vector2(0f, 1f);
            promptRt.anchoredPosition = new Vector2(4f, -534f);
            promptRt.sizeDelta = new Vector2(620f, 32f);

            _launchPromptText = promptGO.AddComponent<TextMeshProUGUI>();
            _launchPromptText.text = "<color=#4CE8FF><b>[ENTER / SPACE] Launch</b></color>   <color=#7E74B8>|</color>   <color=#C8C0FF>[BACKSPACE] Cancel Lock   |   [ESC] Pause</color>";
            _launchPromptText.fontSize = 16;
            _launchPromptText.characterSpacing = 1f;
            _launchPromptText.alignment = TextAlignmentOptions.MidlineLeft;
        }

        private void BuildWelcomeCosmicBackdrop(Transform parent)
        {
            var artLayer = CreateUIObject("CosmicArtLayer", parent);
            StretchToParent(artLayer.GetComponent<RectTransform>());

            // Subtle upper-left dark cosmic moon behind title (just like Space Runner)
            CreateCircleElement(artLayer.transform, "BgMoonLeft",
                new Vector2(-620f, 390f), 430f, new Color(0.18f, 0.14f, 0.50f, 0.32f));

            // Twinkling stars restricted to open cosmic right/center sky so left hero text stays spotless
            System.Random rng = new System.Random(42);
            for (int i = 0; i < 32; i++)
            {
                float sx = (float)(-80.0 + rng.NextDouble() * 990.0);
                float sy = (float)(rng.NextDouble() * 960.0 - 480.0);
                float size = (float)(2.5 + rng.NextDouble() * 4.5);
                float alpha = (float)(0.20 + rng.NextDouble() * 0.45);
                CreateCircleElement(artLayer.transform, $"Star_{i}",
                    new Vector2(sx, sy), size, new Color(1f, 0.98f, 0.95f, alpha));
            }

            // Bottom subtle horizon waves / silhouette
            var horizonBase = CreateUIObject("HorizonBase", artLayer.transform);
            var hbRt = horizonBase.GetComponent<RectTransform>();
            hbRt.anchorMin = new Vector2(0f, 0f);
            hbRt.anchorMax = new Vector2(1f, 0f);
            hbRt.pivot = new Vector2(0.5f, 0f);
            hbRt.anchoredPosition = Vector2.zero;
            hbRt.sizeDelta = new Vector2(0f, 130f);
            var hbImg = horizonBase.AddComponent<Image>();
            hbImg.color = new Color(0.08f, 0.11f, 0.36f, 0.55f);

            // Far-right ringed violet planet
            CreateCircleElement(artLayer.transform, "RightPlanetHalo",
                new Vector2(730f, 200f), 260f, new Color(0.55f, 0.38f, 0.95f, 0.16f), useSoftGlow: true);
            CreateCircleElement(artLayer.transform, "RightPlanet",
                new Vector2(730f, 200f), 190f, new Color(0.28f, 0.22f, 0.64f, 0.92f));
            CreateCircleElement(artLayer.transform, "RightPlanetBand",
                new Vector2(710f, 220f), 110f, new Color(0.42f, 0.35f, 0.82f, 0.35f));

            // Hero glowing Golden-Orange Planet/Sun (Space Runner centerpiece!)
            CreateCircleElement(artLayer.transform, "SunOuterGlow",
                new Vector2(280f, 40f), 580f, new Color(1f, 0.58f, 0.20f, 0.26f), useSoftGlow: true);
            CreateCircleElement(artLayer.transform, "SunBody",
                new Vector2(280f, 40f), 420f, new Color(1f, 0.54f, 0.22f, 1f));
            CreateCircleElement(artLayer.transform, "SunInnerGlow",
                new Vector2(240f, 70f), 260f, new Color(1f, 0.78f, 0.30f, 0.72f));
            // Stylized craters
            CreateCircleElement(artLayer.transform, "SunSpotA",
                new Vector2(360f, 110f), 96f, new Color(1f, 0.90f, 0.56f, 0.85f));
            CreateCircleElement(artLayer.transform, "SunSpotB",
                new Vector2(200f, -45f), 112f, new Color(0.92f, 0.38f, 0.14f, 0.55f));
            CreateCircleElement(artLayer.transform, "SunSpotC",
                new Vector2(335f, -55f), 58f, new Color(1f, 0.88f, 0.52f, 0.75f));

            // Smaller glowing orange moon upper center-left
            CreateCircleElement(artLayer.transform, "SmallSunGlow",
                new Vector2(-130f, 195f), 170f, new Color(1f, 0.55f, 0.20f, 0.22f), useSoftGlow: true);
            CreateCircleElement(artLayer.transform, "SmallSun",
                new Vector2(-130f, 195f), 120f, new Color(0.98f, 0.50f, 0.20f, 0.95f));
            CreateCircleElement(artLayer.transform, "SmallSunHighlight",
                new Vector2(-148f, 212f), 56f, new Color(1f, 0.80f, 0.36f, 0.80f));

            // Stylized Cosmic Platform Island bottom-right (matching Space Runner right cliff/ship anchor)
            var platform = CreateRoundedGlassCard(
                artLayer.transform, "CosmicPlatform",
                new Vector2(0.5f, 0.5f), new Vector2(470f, -240f), new Vector2(460f, 42f),
                new Color(0.84f, 0.26f, 0.42f, 0.92f), new Color(1f, 0.55f, 0.65f, 0.55f)
            );
            var underCliff = CreateRoundedGlassCard(
                platform.transform, "PlatformBase",
                new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(360f, 64f),
                new Color(0.28f, 0.12f, 0.42f, 0.94f), new Color(0.45f, 0.20f, 0.65f, 0.4f)
            );
            underCliff.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            underCliff.transform.SetAsFirstSibling();

            // Hero PlayerShip sprite flying gracefully across the glowing planet
            Sprite shipSprite = null;
            var scenePlayer = FindAnyObjectByType<PlayerShip>();
            if (scenePlayer != null)
            {
                var sr = scenePlayer.GetComponentInChildren<SpriteRenderer>();
                if (sr != null) shipSprite = sr.sprite;
            }

            if (shipSprite != null)
            {
                // Soft cyan thruster glow behind ship
                CreateCircleElement(artLayer.transform, "ShipGlow",
                    new Vector2(465f, 155f), 250f, new Color(0.30f, 0.90f, 1f, 0.22f), useSoftGlow: true);

                var shipGO = CreateUIObject("HeroShipArtwork", artLayer.transform);
                _heroShipRect = shipGO.GetComponent<RectTransform>();
                _heroShipBasePos = new Vector2(465f, 155f);
                _heroShipRect.anchoredPosition = _heroShipBasePos;
                _heroShipRect.sizeDelta = new Vector2(210f, 210f);
                _heroShipRect.localRotation = Quaternion.Euler(0f, 0f, -24f);

                var shipImg = shipGO.AddComponent<Image>();
                shipImg.sprite = shipSprite;
                shipImg.preserveAspect = true;
                AddSoftShadow(shipGO, new Color(0.05f, 0.02f, 0.18f, 0.55f), new Vector2(10f, -12f));
            }
        }

        private void ShowDebriefModal(bool isVictory)
        {
            _isDebriefVisible = true;
            SetHelpPanel(false);
            SetPausePanel(false);

            if (gameOverPanel == null)
            {
                CreateRuntimeDebriefPanel();
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
                gameOverPanel.transform.SetAsLastSibling();
            }

            int score = ScoreTracker.Instance != null ? ScoreTracker.Instance.Score : 0;
            int wave = WaveDirector.Instance != null ? WaveDirector.Instance.CurrentWaveIndex + 1 : 1;
            int wpm = ScoreTracker.Instance != null ? Mathf.RoundToInt(ScoreTracker.Instance.WPM) : 0;
            float acc = ScoreTracker.Instance != null ? ScoreTracker.Instance.Accuracy : 0f;
            int correctLetters = ScoreTracker.Instance != null ? ScoreTracker.Instance.CorrectLettersCount : 0;
            int typos = ScoreTracker.Instance != null ? ScoreTracker.Instance.TypoCount : 0;

            if (_debriefTitleText != null)
            {
                _debriefTitleText.text = isVictory ? "MISSION ACCOMPLISHED" : "GAME OVER";
                _debriefTitleText.color = isVictory
                    ? new Color(0.36f, 0.92f, 0.65f)
                    : new Color(1f, 0.42f, 0.54f);
            }

            if (_debriefSubtitleText != null)
            {
                _debriefSubtitleText.text = isVictory
                    ? "ALL COSMIC SECTORS SECURED"
                    : "BASE DEFENSES BREACHED -- MISSION DEBRIEF";
            }

            if (_debriefValueTexts != null && _debriefValueTexts.Length >= 6)
            {
                _debriefValueTexts[0].text = $"{score:D5}";
                _debriefValueTexts[1].text = $"WAVE {wave}";
                _debriefValueTexts[2].text = $"{wpm} WPM";
                _debriefValueTexts[3].text = $"{acc:F1}%";
                _debriefValueTexts[4].text = $"{correctLetters}";
                _debriefValueTexts[5].text = $"{typos}";
            }
        }

        private void CreateRuntimeDebriefPanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            gameOverPanel = CreateModalOverlay("GameOverModalPanel", canvas.transform);

            var card = CreateRoundedGlassCard(
                gameOverPanel.transform, "DebriefCard",
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 610f),
                new Color(0.08f, 0.05f, 0.24f, 0.96f), new Color(0.45f, 0.68f, 1f, 0.55f)
            );

            // Title & Subtitle
            _debriefTitleText = CreateModalHeader(card.transform, "GAME OVER", "MISSION DEBRIEF", out _debriefSubtitleText);

            // Stats Container
            var rowsHolder = CreateUIObject("DebriefRows", card.transform);
            var rowsRt = rowsHolder.GetComponent<RectTransform>();
            rowsRt.anchorMin = new Vector2(0.5f, 0.5f);
            rowsRt.anchorMax = new Vector2(0.5f, 0.5f);
            rowsRt.pivot = new Vector2(0.5f, 0.5f);
            rowsRt.anchoredPosition = new Vector2(0f, -8f);
            rowsRt.sizeDelta = new Vector2(760f, 360f);

            string[] labels = new string[]
            {
                "Final Score",
                "Sector Reached",
                "Typing Speed",
                "Accuracy",
                "Letters Typed",
                "Typos Recorded"
            };

            _debriefValueTexts = new TextMeshProUGUI[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                CreateCleanRow(rowsHolder.transform, i, labels[i], "0", 52f, 58f, out _debriefValueTexts[i]);
            }

            // Bottom Action Buttons
            CreateRoundedButton(
                card.transform, "RestartButton", "RESTART MISSION",
                new Vector2(0.5f, 0f), new Vector2(-120f, 66f), new Vector2(260f, 54f),
                new Color(0.05f, 0.72f, 0.94f, 1f), new Color(0.22f, 0.84f, 1f, 1f), Color.white, 19f,
                RestartMission
            );

            CreateRoundedButton(
                card.transform, "QuitDebriefButton", "QUIT",
                new Vector2(0.5f, 0f), new Vector2(160f, 66f), new Vector2(150f, 54f),
                new Color(0.15f, 0.10f, 0.36f, 0.92f), new Color(0.75f, 0.18f, 0.36f, 0.95f), Color.white, 18f,
                QuitGame, new Color(0.50f, 0.45f, 0.90f, 0.55f)
            );

            // Bottom Hint
            var hintGO = CreateUIObject("DebriefPrompt", card.transform);
            var hintRt = hintGO.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0.5f, 0f);
            hintRt.anchorMax = new Vector2(0.5f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.anchoredPosition = new Vector2(0f, 16f);
            hintRt.sizeDelta = new Vector2(600f, 30f);

            _debriefPromptText = hintGO.AddComponent<TextMeshProUGUI>();
            _debriefPromptText.text = "<color=#B8B0FF>Press [ENTER] or [SPACE] to restart</color>";
            _debriefPromptText.fontSize = 16;
            _debriefPromptText.alignment = TextAlignmentOptions.Center;
        }

        private void CreateRuntimeHelpPanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            helpPanel = CreateModalOverlay("HelpModalPanel", canvas.transform);

            var card = CreateRoundedGlassCard(
                helpPanel.transform, "HelpCard",
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1020f, 590f),
                new Color(0.08f, 0.05f, 0.24f, 0.96f), new Color(0.32f, 0.82f, 1f, 0.60f)
            );

            CreateModalHeader(card.transform, "BOOLEAN SHIELD PROTOCOL", "COMBAT LOGIC & TACTICAL CONTROLS", out _);

            var rowsHolder = CreateUIObject("HelpRows", card.transform);
            var rowsRt = rowsHolder.GetComponent<RectTransform>();
            rowsRt.anchorMin = new Vector2(0.5f, 0.5f);
            rowsRt.anchorMax = new Vector2(0.5f, 0.5f);
            rowsRt.pivot = new Vector2(0.5f, 0.5f);
            rowsRt.anchoredPosition = new Vector2(0f, -6f);
            rowsRt.sizeDelta = new Vector2(920f, 360f);

            var rules = new (string label, string val)[]
            {
                ("Vulnerable(S, C) = !S || C", "Cruisers take hits when Shield DOWN or Charge 100%"),
                ("SpawnAllowed(F, B) = !F && !B", "Max 12 ships on screen; paused while Boss is active"),
                ("NoPenalty(W, A) = !W || !A", "Green Escort Pods are allies; dock for +30 Charge"),
                ("Charge Burst  [SPACE]", "Clears lower-screen enemies at 100% Charge"),
                ("Cancel Lock  [BACKSPACE]", "Releases your current target lock-on"),
                ("Pause Game  [ESC]", "Pauses simulation & opens Pause menu")
            };

            for (int i = 0; i < rules.Length; i++)
            {
                CreateCleanRow(rowsHolder.transform, i, rules[i].label, rules[i].val, 52f, 58f, out _, 0.40f);
            }

            CreateRoundedButton(
                card.transform, "CloseHelpButton", "CLOSE GUIDE (F1)",
                new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(260f, 52f),
                new Color(0.05f, 0.72f, 0.94f, 1f), new Color(0.22f, 0.84f, 1f, 1f), Color.white, 18f,
                () => SetHelpPanel(false)
            );
        }

        private void CreateRuntimePausePanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            pausePanel = CreateModalOverlay("PauseModalPanel", canvas.transform);

            var card = CreateRoundedGlassCard(
                pausePanel.transform, "PauseCard",
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 410f),
                new Color(0.08f, 0.05f, 0.24f, 0.96f), new Color(0.45f, 0.68f, 1f, 0.55f)
            );

            CreateModalHeader(card.transform, "MISSION PAUSED", "SIMULATION FROZEN", out _);

            CreateRoundedButton(
                card.transform, "ResumeButton", "RESUME MISSION (ESC)",
                new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(340f, 56f),
                new Color(0.05f, 0.72f, 0.94f, 1f), new Color(0.22f, 0.84f, 1f, 1f), Color.white, 19f,
                () => GameManager.Instance?.ResumeGame()
            );

            CreateRoundedButton(
                card.transform, "PauseHelpButton", "SHIELD GUIDE (F1)",
                new Vector2(0.5f, 0.5f), new Vector2(0f, -52f), new Vector2(340f, 52f),
                new Color(0.15f, 0.10f, 0.38f, 0.92f), new Color(0.25f, 0.18f, 0.56f, 0.98f), Color.white, 18f,
                ToggleHelpPanel, new Color(0.50f, 0.45f, 0.90f, 0.55f)
            );

            CreateRoundedButton(
                card.transform, "PauseRestartButton", "RESTART MISSION",
                new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(340f, 52f),
                new Color(0.15f, 0.10f, 0.38f, 0.92f), new Color(0.75f, 0.18f, 0.36f, 0.95f), Color.white, 18f,
                RestartMission, new Color(0.50f, 0.45f, 0.90f, 0.55f)
            );
        }

        #endregion

        #region Clean UI Primitives & Procedural Sprites

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreateFullScreenContainer(string name, Transform parent)
        {
            var go = CreateUIObject(name, parent);
            StretchToParent(go.GetComponent<RectTransform>());
            return go;
        }

        private GameObject CreateModalOverlay(string name, Transform parent)
        {
            var go = CreateFullScreenContainer(name, parent);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.04f, 0.02f, 0.14f, 0.86f);
            return go;
        }

        private static void StretchToParent(RectTransform rt, float paddingX = 0f, float paddingY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(paddingX, paddingY);
            rt.offsetMax = new Vector2(-paddingX, -paddingY);
        }

        private GameObject CreateRoundedGlassCard(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color fillColor, Color borderColor)
        {
            var card = CreateUIObject(name, parent);
            var rt = card.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = card.AddComponent<Image>();
            img.sprite = GetRoundedRectSprite();
            img.type = Image.Type.Sliced;
            img.color = fillColor;

            if (borderColor.a > 0.01f)
            {
                var borderGO = CreateUIObject("RoundedBorder", card.transform);
                StretchToParent(borderGO.GetComponent<RectTransform>());
                var borderImg = borderGO.AddComponent<Image>();
                borderImg.sprite = GetRoundedOutlineSprite();
                borderImg.type = Image.Type.Sliced;
                borderImg.color = borderColor;
                borderImg.raycastTarget = false;
            }

            return card;
        }

        private void CreateRoundedButton(
            Transform parent, string name, string text,
            Vector2 anchor, Vector2 pos, Vector2 size,
            Color normalColor, Color hoverColor, Color textColor, float fontSize,
            Action onClick, Color? borderColor = null)
        {
            var btnGO = CreateUIObject(name, parent);
            var rt = btnGO.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = btnGO.AddComponent<Image>();
            img.sprite = GetRoundedRectSprite();
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            if (borderColor.HasValue)
            {
                var borderGO = CreateUIObject("Border", btnGO.transform);
                StretchToParent(borderGO.GetComponent<RectTransform>());
                var borderImg = borderGO.AddComponent<Image>();
                borderImg.sprite = GetRoundedOutlineSprite();
                borderImg.type = Image.Type.Sliced;
                borderImg.color = borderColor.Value;
                borderImg.raycastTarget = false;
            }

            var btn = btnGO.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = hoverColor;
            colors.pressedColor = normalColor * 0.85f;
            colors.selectedColor = hoverColor;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var labelGO = CreateUIObject("Label", btnGO.transform);
            StretchToParent(labelGO.GetComponent<RectTransform>(), 14f, 4f);
            var tmp = labelGO.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }

        private TextMeshProUGUI CreateModalHeader(Transform card, string title, string subtitle, out TextMeshProUGUI subtitleTmp)
        {
            var titleGO = CreateUIObject("ModalTitle", card);
            var titleRt = titleGO.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -34f);
            titleRt.sizeDelta = new Vector2(820f, 52f);

            var titleTmp = titleGO.AddComponent<TextMeshProUGUI>();
            titleTmp.text = title;
            titleTmp.fontSize = 36;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.characterSpacing = 4f;
            titleTmp.color = Color.white;
            titleTmp.alignment = TextAlignmentOptions.Center;

            var subGO = CreateUIObject("ModalSubtitle", card);
            var subRt = subGO.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 1f);
            subRt.anchorMax = new Vector2(0.5f, 1f);
            subRt.pivot = new Vector2(0.5f, 1f);
            subRt.anchoredPosition = new Vector2(0f, -86f);
            subRt.sizeDelta = new Vector2(820f, 28f);

            subtitleTmp = subGO.AddComponent<TextMeshProUGUI>();
            subtitleTmp.text = subtitle;
            subtitleTmp.fontSize = 15;
            subtitleTmp.characterSpacing = 2.5f;
            subtitleTmp.color = new Color(0.55f, 0.85f, 1f, 0.9f);
            subtitleTmp.alignment = TextAlignmentOptions.Center;

            // Subtle divider line
            var divider = CreateUIObject("HeaderDivider", card);
            var divRt = divider.GetComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0.08f, 1f);
            divRt.anchorMax = new Vector2(0.92f, 1f);
            divRt.pivot = new Vector2(0.5f, 1f);
            divRt.anchoredPosition = new Vector2(0f, -120f);
            divRt.sizeDelta = new Vector2(0f, 1.5f);
            var divImg = divider.AddComponent<Image>();
            divImg.color = new Color(0.45f, 0.65f, 1f, 0.25f);

            return titleTmp;
        }

        private void CreateCleanRow(
            Transform parent, int index, string label, string value,
            float rowHeight, float rowStep, out TextMeshProUGUI valueTmp, float splitRatio = 0.42f)
        {
            var rowGO = CreateUIObject($"Row_{index}", parent);
            var rt = rowGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -index * rowStep);
            rt.sizeDelta = new Vector2(0f, rowHeight);

            var img = rowGO.AddComponent<Image>();
            img.sprite = GetRoundedRectSprite();
            img.type = Image.Type.Sliced;
            img.color = index % 2 == 0
                ? new Color(0.14f, 0.11f, 0.36f, 0.72f)
                : new Color(0.11f, 0.08f, 0.28f, 0.45f);

            var labelGO = CreateUIObject("Label", rowGO.transform);
            var labelRt = labelGO.GetComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(splitRatio, 1f);
            labelRt.offsetMin = new Vector2(22f, 0f);
            labelRt.offsetMax = new Vector2(-8f, 0f);

            var labelTmp = labelGO.AddComponent<TextMeshProUGUI>();
            labelTmp.text = label;
            labelTmp.fontSize = 18;
            labelTmp.fontStyle = FontStyles.Bold;
            labelTmp.characterSpacing = 0.8f;
            labelTmp.color = new Color(0.42f, 0.88f, 1f, 1f);
            labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
            labelTmp.textWrappingMode = TextWrappingModes.NoWrap;

            var valGO = CreateUIObject("Value", rowGO.transform);
            var valRt = valGO.GetComponent<RectTransform>();
            valRt.anchorMin = new Vector2(splitRatio, 0f);
            valRt.anchorMax = new Vector2(1f, 1f);
            valRt.offsetMin = new Vector2(8f, 0f);
            valRt.offsetMax = new Vector2(-22f, 0f);

            valueTmp = valGO.AddComponent<TextMeshProUGUI>();
            valueTmp.text = value;
            valueTmp.fontSize = 18;
            valueTmp.characterSpacing = 0.6f;
            valueTmp.color = Color.white;
            valueTmp.alignment = TextAlignmentOptions.MidlineRight;
            valueTmp.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void CreateCircleElement(Transform parent, string name, Vector2 pos, float diameter, Color color, bool useSoftGlow = false)
        {
            var go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(diameter, diameter);

            var img = go.AddComponent<Image>();
            img.sprite = useSoftGlow ? GetSoftGlowSprite() : GetCircleSprite();
            img.color = color;
            img.raycastTarget = false;
        }

        private static void AddSoftShadow(GameObject go, Color shadowColor, Vector2 offset)
        {
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = shadowColor;
            shadow.effectDistance = offset;
        }

        private Sprite GetGradientSkySprite()
        {
            if (_gradientSkySprite != null) return _gradientSkySprite;

            const int w = 4;
            const int h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _generatedTextures.Add(tex);

            Color bottom = new Color32(28, 66, 158, 255);
            Color mid = new Color32(58, 24, 128, 255);
            Color top = new Color32(20, 10, 62, 255);

            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                Color c = t < 0.52f
                    ? Color.Lerp(bottom, mid, t / 0.52f)
                    : Color.Lerp(mid, top, (t - 0.52f) / 0.48f);

                for (int x = 0; x < w; x++)
                {
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();

            _gradientSkySprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return _gradientSkySprite;
        }

        private Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _generatedTextures.Add(tex);

            float center = (size - 1) * 0.5f;
            float radius = center - 1.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _circleSprite;
        }

        private Sprite GetSoftGlowSprite()
        {
            if (_softGlowSprite != null) return _softGlowSprite;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _generatedTextures.Add(tex);

            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01(1f - dist);
                    float alpha = t * t * t;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            _softGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _softGlowSprite;
        }

        private Sprite GetRoundedRectSprite()
        {
            if (_roundedRectSprite != null) return _roundedRectSprite;

            const int size = 64;
            const float radius = 14f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _generatedTextures.Add(tex);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = SignedDistanceRoundedBox(x, y, size, size, radius);
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            _roundedRectSprite = Sprite.Create(
                tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16)
            );
            return _roundedRectSprite;
        }

        private Sprite GetRoundedOutlineSprite()
        {
            if (_roundedOutlineSprite != null) return _roundedOutlineSprite;

            const int size = 64;
            const float radius = 14f;
            const float thickness = 2.0f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _generatedTextures.Add(tex);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = SignedDistanceRoundedBox(x, y, size, size, radius);
                    float outer = Mathf.Clamp01(0.5f - dist);
                    float inner = Mathf.Clamp01(0.5f - (dist + thickness));
                    float alpha = Mathf.Clamp01(outer - inner);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            _roundedOutlineSprite = Sprite.Create(
                tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16)
            );
            return _roundedOutlineSprite;
        }

        private static float SignedDistanceRoundedBox(float px, float py, float width, float height, float radius)
        {
            float halfW = (width - 1f) * 0.5f;
            float halfH = (height - 1f) * 0.5f;
            float dx = Mathf.Abs(px - halfW) - (halfW - radius);
            float dy = Mathf.Abs(py - halfH) - (halfH - radius);
            float outside = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
            float inside = Mathf.Min(Mathf.Max(dx, dy), 0f);
            return outside + inside - radius;
        }

        #endregion
    }
}
