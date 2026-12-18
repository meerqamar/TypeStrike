using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using TypeStrike.Audio;
using TypeStrike.Core;
using TypeStrike.Effects;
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
        [SerializeField] private GameObject signInPanel;
        [SerializeField] private GameObject welcomePanel;
        [SerializeField] private GameObject helpPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject wonPanel;

        private bool _isDebriefVisible;
        private GameFlowState _lastObservedState = GameFlowState.Menu;

        private TextMeshProUGUI _pilotBadgeText;
        private TextMeshProUGUI _signInStatusText;
        private Button _googleSignInButton;
        private GameObject _cancelSignInButtonGO;
        private GameObject _quitSignInButtonGO;
        private Slider _musicSlider;
        private TextMeshProUGUI _musicValueText;
        private Slider _sfxSlider;
        private TextMeshProUGUI _sfxValueText;
        private Image _muteToggleImage;
        private TextMeshProUGUI _muteToggleText;
        private Image _shakeToggleImage;
        private TextMeshProUGUI _shakeToggleText;
        private Image _fullscreenToggleImage;
        private TextMeshProUGUI _fullscreenToggleText;
        private float _lastSfxPreviewTime;
        private bool _isRefreshingSettingsUI;
        private TextMeshProUGUI _debriefTitleText;
        private TextMeshProUGUI _debriefSubtitleText;
        private TextMeshProUGUI[] _debriefValueTexts;
        private TextMeshProUGUI _launchPromptText;
        private TextMeshProUGUI _debriefPromptText;
        private RectTransform _heroShipRect;
        private Vector2 _heroShipBasePos;
        private RectTransform _signInShipRect;
        private Vector2 _signInShipBasePos;
        private readonly List<RectTransform> _breathingGlows = new List<RectTransform>();
        private readonly List<CanvasGroup> _fadingPanels = new List<CanvasGroup>();

        // Cached procedural UI sprites & studio fonts
        private Sprite _gradientSkySprite;
        private Sprite _leftScrimSprite;
        private Sprite _circleSprite;
        private Sprite _softGlowSprite;
        private Sprite _roundedRectSprite;
        private Sprite _roundedOutlineSprite;
        private TMP_FontAsset _displayFont;
        private TMP_FontAsset _uiFont;
        private readonly List<Texture2D> _generatedTextures = new List<Texture2D>();

        public bool IsSignInVisible => signInPanel != null && signInPanel.activeSelf;
        public bool IsWelcomeVisible => welcomePanel != null && welcomePanel.activeSelf;
        public bool IsHelpVisible => helpPanel != null && helpPanel.activeSelf;
        public bool IsSettingsVisible => settingsPanel != null && settingsPanel.activeSelf;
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

            if (GoogleAuthManager.Instance == null && GetComponent<GoogleAuthManager>() == null)
            {
                gameObject.AddComponent<GoogleAuthManager>();
            }
        }

        private void Start()
        {
            _lastObservedState = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameFlowState.Menu;
            if (_lastObservedState == GameFlowState.Menu)
            {
                if (GoogleAuthManager.Instance != null && GoogleAuthManager.Instance.IsSignedIn)
                {
                    HideSignInScreen();
                    ShowWelcomeScreen();
                }
                else
                {
                    HideWelcomeScreen();
                    ShowSignInScreen();
                }
            }
        }

        private void OnEnable()
        {
            GameManager.OnGameOver += HandleGameOver;
            GameManager.OnGameWon += HandleGameWon;
            GoogleAuthManager.OnSignedIn += HandleSignedIn;
            GoogleAuthManager.OnSignedOut += HandleSignedOut;
            GoogleAuthManager.OnAuthStatusChanged += HandleAuthStatusChanged;
            GoogleAuthManager.OnAuthError += HandleAuthError;
        }

        private void OnDisable()
        {
            GameManager.OnGameOver -= HandleGameOver;
            GameManager.OnGameWon -= HandleGameWon;
            GoogleAuthManager.OnSignedIn -= HandleSignedIn;
            GoogleAuthManager.OnSignedOut -= HandleSignedOut;
            GoogleAuthManager.OnAuthStatusChanged -= HandleAuthStatusChanged;
            GoogleAuthManager.OnAuthError -= HandleAuthError;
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

        public void ShowSignInScreen()
        {
            if (signInPanel == null)
            {
                CreateRuntimeSignInPanel();
            }

            if (signInPanel != null)
            {
                TriggerPanelFadeIn(signInPanel);
                RefreshSignInStatus();
            }
        }

        public void HideSignInScreen()
        {
            if (signInPanel != null)
            {
                signInPanel.SetActive(false);
            }
        }

        public void ShowWelcomeScreen()
        {
            if (welcomePanel == null)
            {
                CreateRuntimeWelcomePanel();
            }

            if (welcomePanel != null)
            {
                TriggerPanelFadeIn(welcomePanel);
                RefreshWelcomeProfileUI();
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
            // Option B: Require Google Sign-In before entering gameplay
            if (GoogleAuthManager.Instance == null || !GoogleAuthManager.Instance.IsSignedIn)
            {
                HideWelcomeScreen();
                ShowSignInScreen();
                return;
            }

            HideWelcomeScreen();
            SetHelpPanel(false);
            SetSettingsPanel(false);
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameFlowState.Menu)
            {
                GameManager.Instance.StartGame();
            }
        }

        private void HandleSignedIn(GoogleUserProfile profile)
        {
            HideSignInScreen();
            if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameFlowState.Menu)
            {
                ShowWelcomeScreen();
            }
        }

        private void HandleSignedOut()
        {
            HideWelcomeScreen();
            SetHelpPanel(false);
            SetSettingsPanel(false);
            if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameFlowState.Menu)
            {
                ShowSignInScreen();
            }
        }

        private void HandleAuthStatusChanged(string status)
        {
            if (_signInStatusText != null)
            {
                _signInStatusText.text = $"<color=#4CE8FF>{status}</color>";
            }
        }

        private void HandleAuthError(string error)
        {
            if (_signInStatusText != null)
            {
                _signInStatusText.text = $"<color=#FF6B8A>{error}</color>";
            }
        }

        private void RefreshSignInStatus()
        {
            if (_signInStatusText == null) return;

            bool hasCreds = GoogleAuthManager.Instance != null && GoogleAuthManager.Instance.HasCredentials;
            _signInStatusText.text = hasCreds
                ? "<color=#B8B0FF>Sign in with Google or continue as Guest.</color>"
                : "<color=#B8B0FF>Public build: Click <b>PLAY AS GUEST</b> to start immediately.</color>";
        }

        private void RefreshWelcomeProfileUI()
        {
            if (_pilotBadgeText == null || GoogleAuthManager.Instance == null) return;

            string pilotName = GoogleAuthManager.Instance.IsSignedIn
                ? GoogleAuthManager.Instance.CurrentUser.DisplayName
                : "Guest";
            int bestScore = GoogleAuthManager.Instance.PersonalBestScore;
            _pilotBadgeText.text = $"<color=#4CE8FF><b>{pilotName}</b></color>   <color=#6E65A8>|</color>   <color=#FFD166><b>BEST: {bestScore:D5}</b></color>";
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
            UpdateActivePanelFades();
            UpdateCosmicGlowPulse();
            SyncPauseModalWithGameState();

            // 0. If Sign-In panel is active, animate hero ship and keep auth controls in sync
            if (signInPanel != null && signInPanel.activeSelf)
            {
                if (_signInShipRect != null)
                {
                    float bob = Mathf.Sin(Time.unscaledTime * 1.8f) * 12f;
                    _signInShipRect.anchoredPosition = _signInShipBasePos + new Vector2(0f, bob);
                }

                bool signingIn = GoogleAuthManager.Instance != null && GoogleAuthManager.Instance.IsSigningIn;
                if (_googleSignInButton != null)
                {
                    _googleSignInButton.interactable = !signingIn;
                }
                if (_cancelSignInButtonGO != null && _cancelSignInButtonGO.activeSelf != signingIn)
                {
                    _cancelSignInButtonGO.SetActive(signingIn);
                }
                if (_quitSignInButtonGO != null && _quitSignInButtonGO.activeSelf == signingIn)
                {
                    _quitSignInButtonGO.SetActive(!signingIn);
                }
                return;
            }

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

                // Do not launch while Help or Settings overlay is open above Welcome screen
                if (!IsHelpVisible && !IsSettingsVisible && Keyboard.current != null && (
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
                    TriggerPanelFadeIn(pausePanel);
                    pausePanel.transform.SetAsLastSibling();
                }
            }
            else if (pausePanel != null && pausePanel.activeSelf)
            {
                pausePanel.SetActive(false);
                SetSettingsPanel(false);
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
                if (newState)
                {
                    TriggerPanelFadeIn(helpPanel);
                    helpPanel.transform.SetAsLastSibling();
                }
                else
                {
                    helpPanel.SetActive(false);
                }
            }
        }

        public void SetHelpPanel(bool active)
        {
            if (helpPanel != null)
            {
                if (active)
                {
                    TriggerPanelFadeIn(helpPanel);
                    helpPanel.transform.SetAsLastSibling();
                }
                else
                {
                    helpPanel.SetActive(false);
                }
            }
        }

        public void ToggleSettingsPanel()
        {
            if (settingsPanel == null)
            {
                CreateRuntimeSettingsPanel();
            }

            if (settingsPanel != null)
            {
                bool newState = !settingsPanel.activeSelf;
                SetSettingsPanel(newState);
            }
        }

        public void SetSettingsPanel(bool active)
        {
            if (active && settingsPanel == null)
            {
                CreateRuntimeSettingsPanel();
            }

            if (settingsPanel != null)
            {
                if (active)
                {
                    RefreshSettingsUI();
                    TriggerPanelFadeIn(settingsPanel);
                    settingsPanel.transform.SetAsLastSibling();
                }
                else
                {
                    settingsPanel.SetActive(false);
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
                if (active)
                {
                    TriggerPanelFadeIn(pausePanel);
                    pausePanel.transform.SetAsLastSibling();
                }
                else
                {
                    pausePanel.SetActive(false);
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

        private void CreateRuntimeSignInPanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            signInPanel = CreateFullScreenContainer("SignInModalPanel", canvas.transform);

            // Vibrant Cosmic Sky Gradient Background + Cosmic Art Layer
            var skyGO = CreateUIObject("CosmicSky", signInPanel.transform);
            StretchToParent(skyGO.GetComponent<RectTransform>());
            var skyImg = skyGO.AddComponent<Image>();
            skyImg.sprite = GetGradientSkySprite();
            skyImg.color = Color.white;

            _signInShipRect = BuildWelcomeCosmicBackdrop(signInPanel.transform, out _signInShipBasePos);

            // Left Hero Auth Column (Pro Studio minimal layout, zero text bloat)
            var leftAnchor = CreateUIObject("AuthHeroContent", signInPanel.transform);
            var leftRt = leftAnchor.GetComponent<RectTransform>();
            leftRt.anchorMin = new Vector2(0f, 0.5f);
            leftRt.anchorMax = new Vector2(0f, 0.5f);
            leftRt.pivot = new Vector2(0f, 0.5f);
            leftRt.anchoredPosition = new Vector2(104f, 10f);
            leftRt.sizeDelta = new Vector2(560f, 440f);

            // Studio Game Logo: TYPE + STRIKE
            CreateHeroLogo(leftAnchor.transform);

            // Clean Glass Auth Card
            var authCard = CreateRoundedGlassCard(
                leftAnchor.transform, "PilotAuthCard",
                new Vector2(0f, 1f), new Vector2(0f, -150f), new Vector2(520f, 304f),
                new Color(0.06f, 0.04f, 0.18f, 0.90f), new Color(0.35f, 0.80f, 1f, 0.45f)
            );

            var headerGO = CreateUIObject("AuthHeader", authCard.transform);
            var headerRt = headerGO.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.anchoredPosition = new Vector2(0f, -24f);
            headerRt.sizeDelta = new Vector2(-52f, 34f);
            var headerTmp = headerGO.AddComponent<TextMeshProUGUI>();
            ApplyFont(headerTmp, isDisplay: true);
            headerTmp.text = "SIGN IN TO PLAY";
            headerTmp.fontSize = 24;
            headerTmp.characterSpacing = 3f;
            headerTmp.color = Color.white;
            headerTmp.alignment = TextAlignmentOptions.MidlineLeft;

            _googleSignInButton = CreateRoundedButton(
                authCard.transform, "GoogleSignInButton", "G   SIGN IN WITH GOOGLE",
                new Vector2(0f, 1f), new Vector2(26f, -78f), new Vector2(310f, 54f),
                new Color(0.97f, 0.98f, 1f, 1f), new Color(0.84f, 0.95f, 1f, 1f), new Color(0.07f, 0.10f, 0.24f, 1f), 18f,
                () => GoogleAuthManager.Instance?.BeginSignIn(),
                new Color(0.30f, 0.85f, 1f, 0.85f)
            );

            var cancelBtn = CreateRoundedButton(
                authCard.transform, "CancelSignInButton", "CANCEL",
                new Vector2(1f, 1f), new Vector2(-26f, -78f), new Vector2(140f, 54f),
                new Color(0.16f, 0.10f, 0.40f, 0.92f), new Color(0.75f, 0.18f, 0.36f, 0.95f), Color.white, 17f,
                () => GoogleAuthManager.Instance?.CancelSignIn(),
                new Color(0.55f, 0.48f, 0.95f, 0.65f)
            );
            _cancelSignInButtonGO = cancelBtn.gameObject;
            _cancelSignInButtonGO.SetActive(false);

            var quitBtn = CreateRoundedButton(
                authCard.transform, "QuitSignInButton", "QUIT",
                new Vector2(1f, 1f), new Vector2(-26f, -78f), new Vector2(140f, 54f),
                new Color(0.12f, 0.08f, 0.30f, 0.88f), new Color(0.75f, 0.18f, 0.36f, 0.95f), new Color(0.92f, 0.90f, 1f, 1f), 17f,
                QuitGame, new Color(0.50f, 0.44f, 0.88f, 0.55f)
            );
            _quitSignInButtonGO = quitBtn.gameObject;

            CreateRoundedButton(
                authCard.transform, "GuestSignInButton", "PLAY AS GUEST",
                new Vector2(0f, 1f), new Vector2(26f, -144f), new Vector2(468f, 50f),
                new Color(0.12f, 0.09f, 0.34f, 0.92f), new Color(0.20f, 0.16f, 0.52f, 0.98f), new Color(0.45f, 0.90f, 1f, 1f), 17f,
                () => GoogleAuthManager.Instance?.SignInAsGuest(),
                new Color(0.38f, 0.72f, 1f, 0.55f)
            );

            var statusGO = CreateUIObject("SignInStatusText", authCard.transform);
            var statusRt = statusGO.GetComponent<RectTransform>();
            statusRt.anchorMin = new Vector2(0f, 0f);
            statusRt.anchorMax = new Vector2(1f, 0f);
            statusRt.pivot = new Vector2(0.5f, 0f);
            statusRt.anchoredPosition = new Vector2(0f, 16f);
            statusRt.sizeDelta = new Vector2(-52f, 56f);

            _signInStatusText = statusGO.AddComponent<TextMeshProUGUI>();
            ApplyFont(_signInStatusText, isDisplay: false);
            _signInStatusText.fontSize = 15;
            _signInStatusText.lineSpacing = 8f;
            _signInStatusText.alignment = TextAlignmentOptions.MidlineLeft;
            RefreshSignInStatus();
        }

        private void CreateRuntimeWelcomePanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            welcomePanel = CreateFullScreenContainer("WelcomeModalPanel", canvas.transform);

            // 1. Vibrant Cosmic Sky Gradient Background
            var skyGO = CreateUIObject("CosmicSky", welcomePanel.transform);
            StretchToParent(skyGO.GetComponent<RectTransform>());
            var skyImg = skyGO.AddComponent<Image>();
            skyImg.sprite = GetGradientSkySprite();
            skyImg.color = Color.white;

            // 2. Cosmic Artwork + Atmospheric Left Scrim + Hovering Starfighter
            _heroShipRect = BuildWelcomeCosmicBackdrop(welcomePanel.transform, out _heroShipBasePos);

            // 3. Top-Right Pilot Profile Pill + Sign Out
            var pilotCard = CreateRoundedGlassCard(
                welcomePanel.transform, "PilotProfileBadge",
                new Vector2(1f, 1f), new Vector2(-242f, -38f), new Vector2(430f, 50f),
                new Color(0.06f, 0.04f, 0.18f, 0.90f), new Color(0.38f, 0.78f, 1f, 0.45f)
            );

            var badgeGO = CreateUIObject("PilotBadgeText", pilotCard.transform);
            StretchToParent(badgeGO.GetComponent<RectTransform>(), 20f, 6f);
            _pilotBadgeText = badgeGO.AddComponent<TextMeshProUGUI>();
            ApplyFont(_pilotBadgeText, isDisplay: false);
            _pilotBadgeText.fontSize = 16;
            _pilotBadgeText.characterSpacing = 1f;
            _pilotBadgeText.alignment = TextAlignmentOptions.Center;
            _pilotBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
            _pilotBadgeText.overflowMode = TextOverflowModes.Ellipsis;
            RefreshWelcomeProfileUI();

            CreateRoundedButton(
                welcomePanel.transform, "SignOutButton", "SIGN OUT",
                new Vector2(1f, 1f), new Vector2(-96f, -38f), new Vector2(130f, 50f),
                new Color(0.12f, 0.08f, 0.30f, 0.90f), new Color(0.75f, 0.18f, 0.36f, 0.95f), Color.white, 15f,
                () => GoogleAuthManager.Instance?.SignOut(),
                new Color(0.48f, 0.44f, 0.85f, 0.50f)
            );

            // 4. Clean Studio Home Menu Stack (Left-Aligned, Zero AI Text Walls)
            var leftAnchor = CreateUIObject("HeroContent", welcomePanel.transform);
            var leftRt = leftAnchor.GetComponent<RectTransform>();
            leftRt.anchorMin = new Vector2(0f, 0.5f);
            leftRt.anchorMax = new Vector2(0f, 0.5f);
            leftRt.pivot = new Vector2(0f, 0.5f);
            leftRt.anchoredPosition = new Vector2(104f, 20f);
            leftRt.sizeDelta = new Vector2(540f, 500f);

            // Studio Game Logo: TYPE + STRIKE
            CreateHeroLogo(leftAnchor.transform);

            // Crisp Vertical Menu Buttons (Real Indie/AAA Arcade Hierarchy)
            CreateRoundedButton(
                leftAnchor.transform, "LaunchButton", "PLAY",
                new Vector2(0f, 1f), new Vector2(0f, -154f), new Vector2(320f, 62f),
                new Color(0.05f, 0.72f, 0.96f, 1f), new Color(0.24f, 0.86f, 1f, 1f), Color.white, 24f,
                LaunchMission
            );

            CreateRoundedButton(
                leftAnchor.transform, "GuideButton", "HOW TO PLAY",
                new Vector2(0f, 1f), new Vector2(0f, -230f), new Vector2(320f, 54f),
                new Color(0.10f, 0.07f, 0.28f, 0.88f), new Color(0.20f, 0.15f, 0.48f, 0.96f), new Color(0.95f, 0.95f, 1f, 1f), 20f,
                ToggleHelpPanel, new Color(0.45f, 0.60f, 1f, 0.55f)
            );

            CreateRoundedButton(
                leftAnchor.transform, "SettingsButton", "SETTINGS",
                new Vector2(0f, 1f), new Vector2(0f, -296f), new Vector2(320f, 54f),
                new Color(0.10f, 0.07f, 0.28f, 0.88f), new Color(0.20f, 0.15f, 0.48f, 0.96f), new Color(0.95f, 0.95f, 1f, 1f), 20f,
                ToggleSettingsPanel, new Color(0.45f, 0.60f, 1f, 0.55f)
            );

            CreateRoundedButton(
                leftAnchor.transform, "QuitButton", "QUIT",
                new Vector2(0f, 1f), new Vector2(0f, -362f), new Vector2(320f, 52f),
                new Color(0.09f, 0.06f, 0.24f, 0.82f), new Color(0.75f, 0.18f, 0.36f, 0.95f), new Color(0.88f, 0.88f, 0.98f, 1f), 19f,
                QuitGame, new Color(0.45f, 0.42f, 0.78f, 0.45f)
            );
        }

        private void CreateHeroLogo(Transform parent)
        {
            var titleGO = CreateUIObject("HeroTitle", parent);
            var titleRt = titleGO.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(0f, 1f);
            titleRt.pivot = new Vector2(0f, 1f);
            titleRt.anchoredPosition = Vector2.zero;
            titleRt.sizeDelta = new Vector2(540f, 102f);

            var titleTmp = titleGO.AddComponent<TextMeshProUGUI>();
            ApplyFont(titleTmp, isDisplay: true);
            titleTmp.text = "<color=#FFFFFF>TYPE</color><color=#38E8FF>STRIKE</color>";
            titleTmp.fontSize = 86;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.characterSpacing = 7f;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            AddSoftShadow(titleGO, new Color(0.02f, 0.01f, 0.14f, 0.85f), new Vector2(4f, -5f));

            // Sleek thin glowing cyan accent rule beneath logo
            var accentBar = CreateUIObject("LogoAccentBar", parent);
            var barRt = accentBar.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(0f, 1f);
            barRt.pivot = new Vector2(0f, 1f);
            barRt.anchoredPosition = new Vector2(4f, -112f);
            barRt.sizeDelta = new Vector2(140f, 4f);
            var barImg = accentBar.AddComponent<Image>();
            barImg.color = new Color(0.22f, 0.91f, 1f, 0.92f);
            barImg.raycastTarget = false;
        }

        private RectTransform BuildWelcomeCosmicBackdrop(Transform parent, out Vector2 shipBasePos)
        {
            shipBasePos = new Vector2(430f, 165f);
            var artLayer = CreateUIObject("CosmicArtLayer", parent);
            StretchToParent(artLayer.GetComponent<RectTransform>());

            // 1. High-Res Custom Cosmic Space Illustration (Assets/Resources/UI/CosmicMenuBg.png)
            Texture2D bgTex = Resources.Load<Texture2D>("UI/CosmicMenuBg");
            if (bgTex != null)
            {
                var bgGO = CreateUIObject("CosmicWallpaperArt", artLayer.transform);
                StretchToParent(bgGO.GetComponent<RectTransform>());
                var raw = bgGO.AddComponent<RawImage>();
                raw.texture = bgTex;
                raw.color = Color.white;
                raw.raycastTarget = false;

                var fitter = bgGO.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = (float)bgTex.width / Mathf.Max(1, bgTex.height);
            }
            else
            {
                // Procedural fallback if wallpaper asset is absent
                var sunGlow = CreateCircleElement(artLayer.transform, "SunOuterGlow",
                    new Vector2(280f, 40f), 580f, new Color(1f, 0.58f, 0.20f, 0.26f), useSoftGlow: true);
                _breathingGlows.Add(sunGlow);
                CreateCircleElement(artLayer.transform, "SunBody",
                    new Vector2(280f, 40f), 420f, new Color(1f, 0.54f, 0.22f, 1f));
            }

            // Soft left-side atmospheric dark scrim so menu typography is 100% legible against any backdrop
            var scrimGO = CreateUIObject("LeftContrastScrim", artLayer.transform);
            StretchToParent(scrimGO.GetComponent<RectTransform>());
            var scrimImg = scrimGO.AddComponent<Image>();
            scrimImg.sprite = GetLeftScrimSprite();
            scrimImg.color = Color.white;
            scrimImg.raycastTarget = false;

            // 2. Subtle atmospheric cyan-gold glow pulse behind hero starfighter
            Sprite shipSprite = null;
            var scenePlayer = FindAnyObjectByType<PlayerShip>();
            if (scenePlayer != null)
            {
                var sr = scenePlayer.GetComponentInChildren<SpriteRenderer>();
                if (sr != null) shipSprite = sr.sprite;
            }

            if (shipSprite != null)
            {
                var shipGlow = CreateCircleElement(artLayer.transform, "ShipGlow",
                    shipBasePos, 290f, new Color(0.28f, 0.90f, 1f, 0.28f), useSoftGlow: true);
                _breathingGlows.Add(shipGlow);

                var shipGO = CreateUIObject("HeroShipArtwork", artLayer.transform);
                var shipRt = shipGO.GetComponent<RectTransform>();
                shipRt.anchoredPosition = shipBasePos;
                shipRt.sizeDelta = new Vector2(240f, 240f);
                shipRt.localRotation = Quaternion.Euler(0f, 0f, -26f);

                var shipImg = shipGO.AddComponent<Image>();
                shipImg.sprite = shipSprite;
                shipImg.preserveAspect = true;
                shipImg.raycastTarget = false;
                AddSoftShadow(shipGO, new Color(0.04f, 0.01f, 0.16f, 0.65f), new Vector2(12f, -14f));
                return shipRt;
            }

            return null;
        }

        private void ShowDebriefModal(bool isVictory)
        {
            _isDebriefVisible = true;
            SetHelpPanel(false);
            SetSettingsPanel(false);
            SetPausePanel(false);

            if (gameOverPanel == null)
            {
                CreateRuntimeDebriefPanel();
            }

            if (gameOverPanel != null)
            {
                TriggerPanelFadeIn(gameOverPanel);
                gameOverPanel.transform.SetAsLastSibling();
            }

            int score = ScoreTracker.Instance != null ? ScoreTracker.Instance.Score : 0;
            int wave = WaveDirector.Instance != null ? WaveDirector.Instance.CurrentWaveIndex + 1 : 1;
            int wpm = ScoreTracker.Instance != null ? Mathf.RoundToInt(ScoreTracker.Instance.WPM) : 0;
            float acc = ScoreTracker.Instance != null ? ScoreTracker.Instance.Accuracy : 0f;
            int correctLetters = ScoreTracker.Instance != null ? ScoreTracker.Instance.CorrectLettersCount : 0;
            int typos = ScoreTracker.Instance != null ? ScoreTracker.Instance.TypoCount : 0;

            bool isNewBest = GoogleAuthManager.Instance != null && GoogleAuthManager.Instance.IsSignedIn
                && GoogleAuthManager.Instance.RecordRunScore(score);
            int personalBest = GoogleAuthManager.Instance != null && GoogleAuthManager.Instance.IsSignedIn
                ? GoogleAuthManager.Instance.PersonalBestScore
                : score;
            string pilotName = GoogleAuthManager.Instance != null && GoogleAuthManager.Instance.IsSignedIn
                ? GoogleAuthManager.Instance.CurrentUser.DisplayName.ToUpperInvariant()
                : "PILOT";

            if (_debriefTitleText != null)
            {
                _debriefTitleText.text = isVictory ? "VICTORY" : "GAME OVER";
                _debriefTitleText.color = isVictory
                    ? new Color(0.36f, 0.92f, 0.65f)
                    : new Color(1f, 0.42f, 0.54f);
            }

            if (_debriefSubtitleText != null)
            {
                _debriefSubtitleText.text = isVictory
                    ? $"{pilotName}  -  ALL 6 WAVES CLEARED"
                    : $"{pilotName}  -  ALL LIVES LOST";
            }

            if (_debriefValueTexts != null && _debriefValueTexts.Length >= 7)
            {
                _debriefValueTexts[0].text = $"{score:D5}";
                _debriefValueTexts[1].text = isNewBest
                    ? $"<color=#FFD166><b>{personalBest:D5}  (NEW RECORD!)</b></color>"
                    : $"{personalBest:D5}";
                _debriefValueTexts[2].text = $"WAVE {wave}";
                _debriefValueTexts[3].text = $"{wpm} WPM";
                _debriefValueTexts[4].text = $"{acc:F1}%";
                _debriefValueTexts[5].text = $"{correctLetters}";
                _debriefValueTexts[6].text = $"{typos}";
            }
        }

        private void CreateRuntimeDebriefPanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            gameOverPanel = CreateModalOverlay("GameOverModalPanel", canvas.transform);

            var card = CreateRoundedGlassCard(
                gameOverPanel.transform, "DebriefCard",
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 656f),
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
            rowsRt.anchoredPosition = new Vector2(0f, -6f);
            rowsRt.sizeDelta = new Vector2(760f, 400f);

            string[] labels = new string[]
            {
                "Final Score",
                "Personal Best",
                "Wave Reached",
                "Typing Speed",
                "Accuracy",
                "Letters Typed",
                "Typos"
            };

            _debriefValueTexts = new TextMeshProUGUI[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                CreateCleanRow(rowsHolder.transform, i, labels[i], "0", 48f, 54f, out _debriefValueTexts[i]);
            }

            // Bottom Action Buttons
            CreateRoundedButton(
                card.transform, "RestartButton", "PLAY AGAIN",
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
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1020f, 640f),
                new Color(0.08f, 0.05f, 0.24f, 0.96f), new Color(0.32f, 0.82f, 1f, 0.60f)
            );

            CreateModalHeader(card.transform, "HOW TO PLAY", "CONTROLS, SHIELDS & BOSS GUIDE", out _);

            // Tab 1 Container: Clean Player Controls & Combat Guide (default visible)
            var guideHolder = CreateUIObject("HelpGuideRows", card.transform);
            var guideRt = guideHolder.GetComponent<RectTransform>();
            guideRt.anchorMin = new Vector2(0.5f, 0.5f);
            guideRt.anchorMax = new Vector2(0.5f, 0.5f);
            guideRt.pivot = new Vector2(0.5f, 0.5f);
            guideRt.anchoredPosition = new Vector2(0f, -34f);
            guideRt.sizeDelta = new Vector2(920f, 354f);

            var guideRules = new (string label, string val)[]
            {
                ("TYPE WORDS", "Lock onto descending enemies and fire plasma bolts"),
                ("SHIELDED CRUISERS", "Attack when EXPOSED (shield down) or at 100% Charge"),
                ("GREEN ESCORT PODS", "Allied ships — let them dock for +30% Charge & +50 pts"),
                ("CHARGE BURST  [SPACE]", "Clears lower-screen enemies when Charge reaches 100%"),
                ("CANCEL LOCK  [BACKSPACE]", "Release your current target (-10% Charge)"),
                ("PAUSE  [ESC]  |  HELP  [F1]", "Pause mission or open this guide anytime")
            };

            for (int i = 0; i < guideRules.Length; i++)
            {
                CreateCleanRow(guideHolder.transform, i, guideRules[i].label, guideRules[i].val, 52f, 58f, out _, 0.34f, leftAlignValue: true);
            }

            // Tab 2 Container: Plain-English Shields, Allies & Boss Guide (zero confusing math symbols!)
            var logicHolder = CreateUIObject("HelpLogicRows", card.transform);
            var logicRt = logicHolder.GetComponent<RectTransform>();
            logicRt.anchorMin = new Vector2(0.5f, 0.5f);
            logicRt.anchorMax = new Vector2(0.5f, 0.5f);
            logicRt.pivot = new Vector2(0.5f, 0.5f);
            logicRt.anchoredPosition = new Vector2(0f, -34f);
            logicRt.sizeDelta = new Vector2(920f, 354f);

            var logicRules = new (string label, string val)[]
            {
                ("SHIELDED CRUISERS", "Shield stays UP 3s then drops 1.5s — or pierce at 100% Charge"),
                ("ALLIED ESCORT PODS", "Never type green words — shooting an ally costs 1 Life"),
                ("OVERMIND BOSS  (P1)", "Final Wave flagship — hit when shield drops or at 100% Charge"),
                ("OVERMIND BOSS  (P2)", "Dual shield generators — exposed whenever S1 or S2 powers down"),
                ("CHARGE ECONOMY", "+10% clean word  |  +30% ally docked  |  -20% typo"),
                ("COMBO MULTIPLIER", "Every 5 clean words boosts score up to x5 (resets on typo)")
            };

            for (int i = 0; i < logicRules.Length; i++)
            {
                CreateCleanRow(logicHolder.transform, i, logicRules[i].label, logicRules[i].val, 52f, 58f, out _, 0.34f, leftAlignValue: true);
            }
            logicHolder.SetActive(false);

            // High-Contrast Segmented Tab Switcher (Dark Navy text on bright Cyan active tab!)
            Button guideTabBtn = null;
            Button logicTabBtn = null;
            Color activeTabCol = new Color(0.18f, 0.85f, 1f, 1f);
            Color activeTabHover = new Color(0.36f, 0.90f, 1f, 1f);
            Color idleTabCol = new Color(0.14f, 0.10f, 0.36f, 0.92f);
            Color idleTabHover = new Color(0.24f, 0.18f, 0.54f, 0.98f);
            Color activeTextCol = new Color(0.05f, 0.06f, 0.18f, 1f);
            Color idleTextCol = Color.white;

            void ApplyTabColors(Button btn, bool active)
            {
                if (btn == null) return;
                var cb = btn.colors;
                cb.normalColor = active ? activeTabCol : idleTabCol;
                cb.highlightedColor = active ? activeTabHover : idleTabHover;
                cb.selectedColor = cb.normalColor;
                btn.colors = cb;
                var txt = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.color = active ? activeTextCol : idleTextCol;
            }

            guideTabBtn = CreateRoundedButton(
                card.transform, "TabGuideButton", "CONTROLS & GUIDE",
                new Vector2(0.5f, 1f), new Vector2(-126f, -124f), new Vector2(236f, 42f),
                activeTabCol, activeTabHover, activeTextCol, 16f,
                () =>
                {
                    guideHolder.SetActive(true);
                    logicHolder.SetActive(false);
                    ApplyTabColors(guideTabBtn, true);
                    ApplyTabColors(logicTabBtn, false);
                },
                new Color(0.45f, 0.78f, 1f, 0.65f)
            );

            logicTabBtn = CreateRoundedButton(
                card.transform, "TabLogicButton", "SHIELDS & BOSS",
                new Vector2(0.5f, 1f), new Vector2(126f, -124f), new Vector2(236f, 42f),
                idleTabCol, idleTabHover, idleTextCol, 16f,
                () =>
                {
                    guideHolder.SetActive(false);
                    logicHolder.SetActive(true);
                    ApplyTabColors(guideTabBtn, false);
                    ApplyTabColors(logicTabBtn, true);
                },
                new Color(0.45f, 0.65f, 1f, 0.55f)
            );

            CreateRoundedButton(
                card.transform, "CloseHelpButton", "CLOSE",
                new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(220f, 50f),
                new Color(0.05f, 0.72f, 0.94f, 1f), new Color(0.22f, 0.84f, 1f, 1f), Color.white, 18f,
                () => SetHelpPanel(false)
            );
        }

        private void CreateRuntimeSettingsPanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            settingsPanel = CreateModalOverlay("SettingsModalPanel", canvas.transform);

            var card = CreateRoundedGlassCard(
                settingsPanel.transform, "SettingsCard",
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 560f),
                new Color(0.08f, 0.05f, 0.24f, 0.96f), new Color(0.32f, 0.82f, 1f, 0.60f)
            );

            CreateModalHeader(card.transform, "SETTINGS", "AUDIO & DISPLAY", out _);

            var rowsHolder = CreateUIObject("SettingsRows", card.transform);
            var rowsRt = rowsHolder.GetComponent<RectTransform>();
            rowsRt.anchorMin = new Vector2(0.5f, 0.5f);
            rowsRt.anchorMax = new Vector2(0.5f, 0.5f);
            rowsRt.pivot = new Vector2(0.5f, 0.5f);
            rowsRt.anchoredPosition = new Vector2(0f, -8f);
            rowsRt.sizeDelta = new Vector2(660f, 320f);

            // Row 0: Music Volume Slider
            _musicSlider = CreateSettingsSliderRow(
                rowsHolder.transform, 0, "MUSIC VOLUME", out _musicValueText,
                val =>
                {
                    if (_isRefreshingSettingsUI) return;
                    AudioManager.Instance?.SetMusicVolume(val);
                    if (_musicValueText != null) _musicValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                }
            );

            // Row 1: SFX Volume Slider
            _sfxSlider = CreateSettingsSliderRow(
                rowsHolder.transform, 1, "SFX VOLUME", out _sfxValueText,
                val =>
                {
                    if (_isRefreshingSettingsUI) return;
                    AudioManager.Instance?.SetSfxVolume(val);
                    if (_sfxValueText != null) _sfxValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
                    if (Time.unscaledTime - _lastSfxPreviewTime >= 0.18f)
                    {
                        _lastSfxPreviewTime = Time.unscaledTime;
                        AudioManager.Instance?.PlaySfxPreview();
                    }
                }
            );

            // Row 2: Mute All Toggle
            CreateSettingsToggleRow(
                rowsHolder.transform, 2, "MUTE ALL AUDIO",
                out _muteToggleImage, out _muteToggleText,
                () =>
                {
                    if (AudioManager.Instance == null) return;
                    AudioManager.Instance.SetMuted(!AudioManager.Instance.IsMuted);
                    RefreshSettingsUI();
                }
            );

            // Row 3: Screen Shake Toggle
            CreateSettingsToggleRow(
                rowsHolder.transform, 3, "SCREEN SHAKE",
                out _shakeToggleImage, out _shakeToggleText,
                () =>
                {
                    if (EffectsManager.Instance == null) return;
                    EffectsManager.Instance.SetScreenShakeEnabled(!EffectsManager.Instance.ScreenShakeEnabled);
                    RefreshSettingsUI();
                }
            );

            // Row 4: Fullscreen Toggle
            CreateSettingsToggleRow(
                rowsHolder.transform, 4, "FULLSCREEN",
                out _fullscreenToggleImage, out _fullscreenToggleText,
                () =>
                {
                    Screen.fullScreen = !Screen.fullScreen;
                    RefreshSettingsUI();
                }
            );

            // Bottom Actions: Reset Defaults + Done
            CreateRoundedButton(
                card.transform, "ResetSettingsButton", "RESET DEFAULTS",
                new Vector2(0.5f, 0f), new Vector2(-132f, 52f), new Vector2(220f, 50f),
                new Color(0.14f, 0.10f, 0.36f, 0.92f), new Color(0.24f, 0.18f, 0.54f, 0.98f), Color.white, 16f,
                () =>
                {
                    AudioManager.Instance?.ResetAudioSettings();
                    EffectsManager.Instance?.SetScreenShakeEnabled(true);
                    RefreshSettingsUI();
                },
                new Color(0.50f, 0.45f, 0.90f, 0.55f)
            );

            CreateRoundedButton(
                card.transform, "CloseSettingsButton", "DONE",
                new Vector2(0.5f, 0f), new Vector2(132f, 52f), new Vector2(220f, 50f),
                new Color(0.05f, 0.72f, 0.94f, 1f), new Color(0.22f, 0.84f, 1f, 1f), Color.white, 18f,
                () => SetSettingsPanel(false)
            );

            RefreshSettingsUI();
        }

        private Slider CreateSettingsSliderRow(
            Transform parent, int index, string label, out TextMeshProUGUI percentText, Action<float> onChanged)
        {
            var row = CreateUIObject($"SettingRow_{index}", parent);
            var rt = row.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -index * 62f);
            rt.sizeDelta = new Vector2(0f, 54f);

            var bg = row.AddComponent<Image>();
            bg.sprite = GetRoundedRectSprite();
            bg.type = Image.Type.Sliced;
            bg.color = index % 2 == 0
                ? new Color(0.14f, 0.10f, 0.36f, 0.65f)
                : new Color(0.10f, 0.07f, 0.28f, 0.48f);

            // Label
            var lblGO = CreateUIObject("Label", row.transform);
            var lblRt = lblGO.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0f, 0f);
            lblRt.anchorMax = new Vector2(0.36f, 1f);
            lblRt.offsetMin = new Vector2(22f, 0f);
            lblRt.offsetMax = new Vector2(-8f, 0f);
            var lblTmp = lblGO.AddComponent<TextMeshProUGUI>();
            ApplyFont(lblTmp, isDisplay: false);
            lblTmp.text = label;
            lblTmp.fontSize = 17;
            lblTmp.fontStyle = FontStyles.Bold;
            lblTmp.color = new Color(0.88f, 0.92f, 1f, 1f);
            lblTmp.alignment = TextAlignmentOptions.MidlineLeft;

            // Interactive Slider
            var sliderGO = CreateUIObject("Slider", row.transform);
            var sliderRt = sliderGO.GetComponent<RectTransform>();
            sliderRt.anchorMin = new Vector2(0.38f, 0.5f);
            sliderRt.anchorMax = new Vector2(0.84f, 0.5f);
            sliderRt.pivot = new Vector2(0.5f, 0.5f);
            sliderRt.anchoredPosition = Vector2.zero;
            sliderRt.sizeDelta = new Vector2(0f, 26f);

            // Track background
            var trackGO = CreateUIObject("Track", sliderGO.transform);
            var trackRt = trackGO.GetComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0f, 0.5f);
            trackRt.anchorMax = new Vector2(1f, 0.5f);
            trackRt.pivot = new Vector2(0.5f, 0.5f);
            trackRt.sizeDelta = new Vector2(0f, 10f);
            var trackImg = trackGO.AddComponent<Image>();
            trackImg.sprite = GetRoundedRectSprite();
            trackImg.type = Image.Type.Sliced;
            trackImg.color = new Color(0.18f, 0.14f, 0.42f, 1f);

            // Fill Area
            var fillArea = CreateUIObject("FillArea", sliderGO.transform);
            var fillAreaRt = fillArea.GetComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRt.pivot = new Vector2(0.5f, 0.5f);
            fillAreaRt.sizeDelta = new Vector2(0f, 10f);

            var fillGO = CreateUIObject("Fill", fillArea.transform);
            var fillRt = fillGO.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImg = fillGO.AddComponent<Image>();
            fillImg.sprite = GetRoundedRectSprite();
            fillImg.type = Image.Type.Sliced;
            fillImg.color = new Color(0.14f, 0.84f, 1f, 1f);

            // Handle Area
            var handleArea = CreateUIObject("HandleArea", sliderGO.transform);
            StretchToParent(handleArea.GetComponent<RectTransform>());
            var handleGO = CreateUIObject("Handle", handleArea.transform);
            var handleRt = handleGO.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(22f, 22f);
            var handleImg = handleGO.AddComponent<Image>();
            handleImg.sprite = GetCircleSprite();
            handleImg.color = Color.white;
            AddSoftShadow(handleGO, new Color(0f, 0.72f, 1f, 0.55f), new Vector2(0f, -2f));

            var slider = sliderGO.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));

            // Percent Label
            var pctGO = CreateUIObject("PercentText", row.transform);
            var pctRt = pctGO.GetComponent<RectTransform>();
            pctRt.anchorMin = new Vector2(0.85f, 0f);
            pctRt.anchorMax = new Vector2(1f, 1f);
            pctRt.offsetMin = new Vector2(4f, 0f);
            pctRt.offsetMax = new Vector2(-20f, 0f);
            percentText = pctGO.AddComponent<TextMeshProUGUI>();
            ApplyFont(percentText, isDisplay: false);
            percentText.text = "100%";
            percentText.fontSize = 17;
            percentText.fontStyle = FontStyles.Bold;
            percentText.color = new Color(0.30f, 0.90f, 1f, 1f);
            percentText.alignment = TextAlignmentOptions.MidlineRight;

            return slider;
        }

        private void CreateSettingsToggleRow(
            Transform parent, int index, string label,
            out Image pillImage, out TextMeshProUGUI pillText, Action onToggle)
        {
            var row = CreateUIObject($"SettingToggle_{index}", parent);
            var rt = row.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -index * 62f);
            rt.sizeDelta = new Vector2(0f, 54f);

            var bg = row.AddComponent<Image>();
            bg.sprite = GetRoundedRectSprite();
            bg.type = Image.Type.Sliced;
            bg.color = index % 2 == 0
                ? new Color(0.14f, 0.10f, 0.36f, 0.65f)
                : new Color(0.10f, 0.07f, 0.28f, 0.48f);

            var lblGO = CreateUIObject("Label", row.transform);
            var lblRt = lblGO.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0f, 0f);
            lblRt.anchorMax = new Vector2(0.65f, 1f);
            lblRt.offsetMin = new Vector2(22f, 0f);
            lblRt.offsetMax = Vector2.zero;
            var lblTmp = lblGO.AddComponent<TextMeshProUGUI>();
            ApplyFont(lblTmp, isDisplay: false);
            lblTmp.text = label;
            lblTmp.fontSize = 17;
            lblTmp.fontStyle = FontStyles.Bold;
            lblTmp.color = new Color(0.88f, 0.92f, 1f, 1f);
            lblTmp.alignment = TextAlignmentOptions.MidlineLeft;

            var btnGO = CreateUIObject("TogglePill", row.transform);
            var btnRt = btnGO.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(1f, 0.5f);
            btnRt.anchorMax = new Vector2(1f, 0.5f);
            btnRt.pivot = new Vector2(1f, 0.5f);
            btnRt.anchoredPosition = new Vector2(-20f, 0f);
            btnRt.sizeDelta = new Vector2(118f, 36f);

            pillImage = btnGO.AddComponent<Image>();
            pillImage.sprite = GetRoundedRectSprite();
            pillImage.type = Image.Type.Sliced;

            var btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = pillImage;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onToggle?.Invoke());
            btnGO.AddComponent<UIButtonHoverScale>();

            var txtGO = CreateUIObject("StateText", btnGO.transform);
            StretchToParent(txtGO.GetComponent<RectTransform>());
            pillText = txtGO.AddComponent<TextMeshProUGUI>();
            ApplyFont(pillText, isDisplay: false);
            pillText.fontSize = 16;
            pillText.fontStyle = FontStyles.Bold;
            pillText.characterSpacing = 1.5f;
            pillText.alignment = TextAlignmentOptions.Center;
        }

        private void RefreshSettingsUI()
        {
            _isRefreshingSettingsUI = true;
            try
            {
                float musicVol = AudioManager.Instance != null ? AudioManager.Instance.MusicVolume : AudioManager.DefaultMusicVolume;
                float sfxVol = AudioManager.Instance != null ? AudioManager.Instance.SfxVolume : AudioManager.DefaultSfxVolume;
                bool isMuted = AudioManager.Instance != null && AudioManager.Instance.IsMuted;
                bool shakeOn = EffectsManager.Instance == null || EffectsManager.Instance.ScreenShakeEnabled;
                bool isFullscreen = Screen.fullScreen;

                if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(musicVol);
                if (_musicValueText != null) _musicValueText.text = $"{Mathf.RoundToInt(musicVol * 100f)}%";

                if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(sfxVol);
                if (_sfxValueText != null) _sfxValueText.text = $"{Mathf.RoundToInt(sfxVol * 100f)}%";

                StyleTogglePill(_muteToggleImage, _muteToggleText, isMuted, activeIsAlert: true);
                StyleTogglePill(_shakeToggleImage, _shakeToggleText, shakeOn, activeIsAlert: false);
                StyleTogglePill(_fullscreenToggleImage, _fullscreenToggleText, isFullscreen, activeIsAlert: false);
            }
            finally
            {
                _isRefreshingSettingsUI = false;
            }
        }

        private static void StyleTogglePill(Image img, TextMeshProUGUI txt, bool isOn, bool activeIsAlert)
        {
            if (img == null || txt == null) return;

            if (isOn)
            {
                img.color = activeIsAlert
                    ? new Color(0.88f, 0.22f, 0.40f, 1f)
                    : new Color(0.06f, 0.72f, 0.94f, 1f);
                txt.text = "ON";
                txt.color = Color.white;
            }
            else
            {
                img.color = new Color(0.18f, 0.14f, 0.40f, 0.95f);
                txt.text = "OFF";
                txt.color = new Color(0.74f, 0.72f, 0.92f, 1f);
            }
        }

        private void CreateRuntimePausePanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            pausePanel = CreateModalOverlay("PauseModalPanel", canvas.transform);

            var card = CreateRoundedGlassCard(
                pausePanel.transform, "PauseCard",
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 470f),
                new Color(0.08f, 0.05f, 0.24f, 0.96f), new Color(0.45f, 0.68f, 1f, 0.55f)
            );

            CreateModalHeader(card.transform, "PAUSED", "PRESS ESC TO RESUME", out _);

            CreateRoundedButton(
                card.transform, "ResumeButton", "RESUME",
                new Vector2(0.5f, 0.5f), new Vector2(0f, 52f), new Vector2(340f, 56f),
                new Color(0.05f, 0.72f, 0.94f, 1f), new Color(0.22f, 0.84f, 1f, 1f), Color.white, 19f,
                () => GameManager.Instance?.ResumeGame()
            );

            CreateRoundedButton(
                card.transform, "PauseHelpButton", "HOW TO PLAY",
                new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(340f, 52f),
                new Color(0.15f, 0.10f, 0.38f, 0.92f), new Color(0.25f, 0.18f, 0.56f, 0.98f), Color.white, 18f,
                ToggleHelpPanel, new Color(0.50f, 0.45f, 0.90f, 0.55f)
            );

            CreateRoundedButton(
                card.transform, "PauseSettingsButton", "SETTINGS",
                new Vector2(0.5f, 0.5f), new Vector2(0f, -84f), new Vector2(340f, 52f),
                new Color(0.15f, 0.10f, 0.38f, 0.92f), new Color(0.25f, 0.18f, 0.56f, 0.98f), Color.white, 18f,
                ToggleSettingsPanel, new Color(0.50f, 0.45f, 0.90f, 0.55f)
            );

            CreateRoundedButton(
                card.transform, "PauseRestartButton", "RESTART",
                new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(340f, 52f),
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
            AddSoftShadow(card, new Color(0.02f, 0.01f, 0.09f, 0.50f), new Vector2(0f, -8f));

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

        private Button CreateRoundedButton(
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
            else
            {
                AddSoftShadow(btnGO, new Color(0.02f, 0.01f, 0.12f, 0.45f), new Vector2(0f, -5f));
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
            btnGO.AddComponent<UIButtonHoverScale>();

            var labelGO = CreateUIObject("Label", btnGO.transform);
            StretchToParent(labelGO.GetComponent<RectTransform>(), 14f, 4f);
            var tmp = labelGO.AddComponent<TextMeshProUGUI>();
            ApplyFont(tmp, isDisplay: true);
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 2f;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return btn;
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
            ApplyFont(titleTmp, isDisplay: true);
            titleTmp.text = title;
            titleTmp.fontSize = 40;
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
            ApplyFont(subtitleTmp, isDisplay: false);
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
            float rowHeight, float rowStep, out TextMeshProUGUI valueTmp, float splitRatio = 0.42f, bool leftAlignValue = false)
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
            ApplyFont(labelTmp, isDisplay: false);
            labelTmp.text = label;
            labelTmp.fontSize = leftAlignValue ? 18 : 17;
            labelTmp.fontStyle = FontStyles.Bold;
            labelTmp.characterSpacing = 0.8f;
            labelTmp.color = new Color(0.42f, 0.88f, 1f, 1f);
            labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
            labelTmp.textWrappingMode = TextWrappingModes.NoWrap;

            var valGO = CreateUIObject("Value", rowGO.transform);
            var valRt = valGO.GetComponent<RectTransform>();
            valRt.anchorMin = new Vector2(splitRatio, 0f);
            valRt.anchorMax = new Vector2(1f, 1f);
            valRt.offsetMin = new Vector2(leftAlignValue ? 14f : 8f, 0f);
            valRt.offsetMax = new Vector2(-22f, 0f);

            valueTmp = valGO.AddComponent<TextMeshProUGUI>();
            ApplyFont(valueTmp, isDisplay: false);
            valueTmp.text = value;
            valueTmp.fontSize = leftAlignValue ? 18.5f : 17;
            valueTmp.characterSpacing = 0.5f;
            valueTmp.color = new Color(0.95f, 0.96f, 1f, 1f);
            valueTmp.alignment = leftAlignValue ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;
            valueTmp.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void ApplyFont(TextMeshProUGUI tmp, bool isDisplay)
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

        private Sprite GetLeftScrimSprite()
        {
            if (_leftScrimSprite != null) return _leftScrimSprite;

            const int w = 256;
            const int h = 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _generatedTextures.Add(tex);

            for (int x = 0; x < w; x++)
            {
                float t = x / (float)(w - 1);
                // Smoothly fade from deep dark indigo on left (0..55%) to fully transparent on right
                float alpha = Mathf.Clamp01(1f - (t / 0.58f));
                alpha = alpha * alpha * 0.78f;
                Color c = new Color(0.03f, 0.02f, 0.12f, alpha);
                for (int y = 0; y < h; y++)
                {
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();

            _leftScrimSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return _leftScrimSprite;
        }

        private RectTransform CreateCircleElement(Transform parent, string name, Vector2 pos, float diameter, Color color, bool useSoftGlow = false)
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
            return rt;
        }

        private void TriggerPanelFadeIn(GameObject panel)
        {
            if (panel == null) return;
            panel.SetActive(true);
            var cg = panel.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = panel.AddComponent<CanvasGroup>();
            }
            cg.alpha = 0f;
            if (!_fadingPanels.Contains(cg))
            {
                _fadingPanels.Add(cg);
            }
        }

        private void UpdateActivePanelFades()
        {
            for (int i = _fadingPanels.Count - 1; i >= 0; i--)
            {
                var cg = _fadingPanels[i];
                if (cg == null || !cg.gameObject.activeInHierarchy)
                {
                    _fadingPanels.RemoveAt(i);
                    continue;
                }

                cg.alpha = Mathf.MoveTowards(cg.alpha, 1f, Time.unscaledDeltaTime * 6.5f);
                if (cg.alpha >= 0.999f)
                {
                    cg.alpha = 1f;
                    _fadingPanels.RemoveAt(i);
                }
            }
        }

        private void UpdateCosmicGlowPulse()
        {
            if (_breathingGlows.Count == 0) return;

            float scale = 1f + 0.045f * Mathf.Sin(Time.unscaledTime * 1.4f);
            for (int i = 0; i < _breathingGlows.Count; i++)
            {
                if (_breathingGlows[i] != null && _breathingGlows[i].gameObject.activeInHierarchy)
                {
                    _breathingGlows[i].localScale = new Vector3(scale, scale, 1f);
                }
            }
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

    /// <summary>
    /// Smoothly scales UI buttons on hover and press for tactile AAA arcade responsiveness.
    /// </summary>
    public class UIButtonHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Vector3 _targetScale = Vector3.one;

        public void OnPointerEnter(PointerEventData eventData) => _targetScale = Vector3.one * 1.045f;
        public void OnPointerExit(PointerEventData eventData) => _targetScale = Vector3.one;
        public void OnPointerDown(PointerEventData eventData) => _targetScale = Vector3.one * 0.965f;
        public void OnPointerUp(PointerEventData eventData) => _targetScale = Vector3.one * 1.045f;

        private void OnDisable()
        {
            _targetScale = Vector3.one;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (Vector3.SqrMagnitude(transform.localScale - _targetScale) > 0.00001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.unscaledDeltaTime * 16f);
            }
        }
    }
}
