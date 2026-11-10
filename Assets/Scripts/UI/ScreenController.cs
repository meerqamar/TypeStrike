using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
using TypeStrike.Core;
using TypeStrike.Waves;

namespace TypeStrike.UI
{
    /// <summary>
    /// Manages overlay screens and modal panels (F1 Help, Pause, Game Over, Victory).
    /// Dynamically constructs the Mission Debrief / Game Over panel with full stats
    /// (Score, Wave, WPM, Accuracy, Correct Letters, Typos) and supports Enter to restart.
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
        private TextMeshProUGUI _debriefTitleText;
        private TextMeshProUGUI _debriefStatsText;
        private TextMeshProUGUI _launchPromptText;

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
            // If starting in Menu state, show the TypeStrike Welcome Screen
            if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameFlowState.Menu)
            {
                ShowWelcomeScreen();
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

        private void Update()
        {
            // 1. If Welcome panel is showing, animate prompt and listen for Enter or Space to launch mission
            if (welcomePanel != null && welcomePanel.activeSelf)
            {
                if (_launchPromptText != null)
                {
                    _launchPromptText.alpha = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 4.5f);
                }

                if (Keyboard.current != null && (
                    Keyboard.current.enterKey.wasPressedThisFrame ||
                    Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
                    Keyboard.current.spaceKey.wasPressedThisFrame))
                {
                    HideWelcomeScreen();
                    if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameFlowState.Menu)
                    {
                        GameManager.Instance.StartGame();
                    }
                }
            }

            // 2. If Game Over or Victory debrief is showing, allow player to press Enter or Space to restart
            if (_isDebriefVisible && Keyboard.current != null)
            {
                if (Keyboard.current.enterKey.wasPressedThisFrame ||
                    Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
                    Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                }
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
            }
        }

        public void SetHelpPanel(bool active)
        {
            if (helpPanel != null)
            {
                helpPanel.SetActive(active);
            }
        }

        public void SetPausePanel(bool active)
        {
            if (pausePanel != null)
            {
                pausePanel.SetActive(active);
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

        private void ShowDebriefModal(bool isVictory)
        {
            _isDebriefVisible = true;

            if (gameOverPanel == null)
            {
                CreateRuntimeDebriefPanel();
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
            }

            // Gather all final statistics
            int score = ScoreTracker.Instance != null ? ScoreTracker.Instance.Score : 0;
            int wave = WaveDirector.Instance != null ? WaveDirector.Instance.CurrentWaveIndex + 1 : 1;
            int wpm = ScoreTracker.Instance != null ? Mathf.RoundToInt(ScoreTracker.Instance.WPM) : 0;
            float acc = ScoreTracker.Instance != null ? ScoreTracker.Instance.Accuracy : 100f;
            int correctLetters = ScoreTracker.Instance != null ? ScoreTracker.Instance.CorrectLettersCount : 0;
            int typos = ScoreTracker.Instance != null ? ScoreTracker.Instance.TypoCount : 0;

            if (_debriefTitleText != null)
            {
                if (isVictory)
                {
                    _debriefTitleText.text = "MISSION ACCOMPLISHED";
                    _debriefTitleText.color = new Color(0.1f, 1f, 0.4f); // Neon Emerald Green
                }
                else
                {
                    _debriefTitleText.text = "HULL BREACHED\nGAME OVER";
                    _debriefTitleText.color = new Color(1f, 0.2f, 0.3f); // Crimson Red
                }
            }

            if (_debriefStatsText != null)
            {
                _debriefStatsText.text =
                    $"<b>--- MISSION DEBRIEF ---</b>\n\n" +
                    $"<color=#88CCFF>FINAL SCORE</color>        : <b>{score:D5}</b>\n" +
                    $"<color=#88CCFF>SECTOR REACHED</color>     : <b>WAVE {wave}</b>\n" +
                    $"<color=#88CCFF>TYPING SPEED</color>       : <b>{wpm} WPM</b>\n" +
                    $"<color=#88CCFF>ACCURACY</color>           : <b>{acc:F1}%</b>\n" +
                    $"<color=#88CCFF>LETTERS TYPED</color>      : <b>{correctLetters}</b>\n" +
                    $"<color=#88CCFF>TYPOS RECORDED</color>     : <b>{typos}</b>\n\n" +
                    $"<color=#FFAA00><b>-- PRESS [ENTER] OR [SPACE] TO RESTART --</b></color>";
            }
        }

        private void CreateRuntimeDebriefPanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            // Full-screen semi-transparent backdrop
            gameOverPanel = new GameObject("GameOverModalPanel", typeof(RectTransform));
            gameOverPanel.transform.SetParent(canvas.transform, false);

            var rt = gameOverPanel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bgImg = gameOverPanel.AddComponent<UnityEngine.UI.Image>();
            bgImg.color = new Color(0.02f, 0.03f, 0.07f, 0.94f); // Dark translucent sci-fi backdrop

            // Inner Card Container
            var card = new GameObject("DebriefCard", typeof(RectTransform));
            card.transform.SetParent(gameOverPanel.transform, false);

            var cardRt = card.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(750f, 580f);
            cardRt.anchoredPosition = Vector2.zero;

            var cardImg = card.AddComponent<UnityEngine.UI.Image>();
            cardImg.color = new Color(0.06f, 0.09f, 0.16f, 0.98f); // Deep navy container

            // Title Text
            var titleGO = new GameObject("DebriefTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(card.transform, false);

            var titleRt = titleGO.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -40f);
            titleRt.sizeDelta = new Vector2(700f, 120f);

            _debriefTitleText = titleGO.GetComponent<TextMeshProUGUI>();
            _debriefTitleText.fontSize = 44;
            _debriefTitleText.fontStyle = FontStyles.Bold;
            _debriefTitleText.alignment = TextAlignmentOptions.Center;

            // Stats Block Text
            var statsGO = new GameObject("DebriefStats", typeof(RectTransform), typeof(TextMeshProUGUI));
            statsGO.transform.SetParent(card.transform, false);

            var statsRt = statsGO.GetComponent<RectTransform>();
            statsRt.anchorMin = new Vector2(0.5f, 0.5f);
            statsRt.anchorMax = new Vector2(0.5f, 0.5f);
            statsRt.pivot = new Vector2(0.5f, 0.5f);
            statsRt.anchoredPosition = new Vector2(0f, -40f);
            statsRt.sizeDelta = new Vector2(650f, 360f);

            _debriefStatsText = statsGO.GetComponent<TextMeshProUGUI>();
            _debriefStatsText.fontSize = 24;
            _debriefStatsText.lineSpacing = 16;
            _debriefStatsText.alignment = TextAlignmentOptions.Center;
            _debriefStatsText.color = Color.white;
        }

        private void CreateRuntimeHelpPanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            helpPanel = new GameObject("HelpModalPanel", typeof(RectTransform));
            helpPanel.transform.SetParent(canvas.transform, false);

            var rt = helpPanel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bgImg = helpPanel.AddComponent<UnityEngine.UI.Image>();
            bgImg.color = new Color(0.03f, 0.05f, 0.10f, 0.92f);

            var textGO = new GameObject("HelpText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGO.transform.SetParent(helpPanel.transform, false);

            var textRt = textGO.GetComponent<RectTransform>();
            textRt.sizeDelta = new Vector2(850f, 600f);
            textRt.anchoredPosition = Vector2.zero;

            var tmp = textGO.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = 22;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.text =
                "<b><size=36><color=#00FFFF>BOOLEAN SHIELD PROTOCOL (F1)</color></size></b>\n\n" +
                "<color=#88CCFF><b>Rule 1: Vulnerable(S, C) = !S || C</b></color>\n" +
                "Shielded Cruisers take damage when Shield is DOWN OR Player is Charged (100%).\n\n" +
                "<color=#88CCFF><b>Rule 2: SpawnAllowed(F, B) = !F && !B</b></color>\n" +
                "Enemies spawn only when Screen is not full and no Boss is active.\n\n" +
                "<color=#88CCFF><b>Rule 3: NoPenalty(W, A) = !W || !A</b></color>\n" +
                "Escort Pods are ALLIES (Green)! Do NOT complete their words! Let them dock for +30 Charge.\n\n" +
                "<color=#FFAA00><b>SPECIAL CONTROLS</b></color>\n" +
                "<b>[SPACE]</b>: Charge Burst (Kills lower-screen enemies at 100% Charge)\n" +
                "<b>[BACKSPACE]</b>: Cancel current lock-on\n" +
                "<b>[F1]</b>: Close this overlay";
        }

        private void CreateRuntimeWelcomePanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            // Full-screen semi-transparent backdrop
            welcomePanel = new GameObject("WelcomeModalPanel", typeof(RectTransform));
            welcomePanel.transform.SetParent(canvas.transform, false);

            var rt = welcomePanel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bgImg = welcomePanel.AddComponent<UnityEngine.UI.Image>();
            bgImg.color = new Color(0.015f, 0.025f, 0.06f, 0.94f); // Deep dark sci-fi backdrop

            // Outer Glowing Border Frame
            var frame = new GameObject("WelcomeCardBorder", typeof(RectTransform));
            frame.transform.SetParent(welcomePanel.transform, false);
            var frameRt = frame.GetComponent<RectTransform>();
            frameRt.sizeDelta = new Vector2(944f, 654f);
            frameRt.anchoredPosition = Vector2.zero;
            var frameImg = frame.AddComponent<UnityEngine.UI.Image>();
            frameImg.color = new Color(0f, 0.85f, 1f, 0.45f); // Glowing cyan border

            // Inner Card Container
            var card = new GameObject("WelcomeCard", typeof(RectTransform));
            card.transform.SetParent(frame.transform, false);

            var cardRt = card.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(940f, 650f);
            cardRt.anchoredPosition = Vector2.zero;

            var cardImg = card.AddComponent<UnityEngine.UI.Image>();
            cardImg.color = new Color(0.04f, 0.065f, 0.13f, 0.99f); // High-contrast deep navy

            // Top Cyan Accent Bar
            var topAccent = new GameObject("TopAccent", typeof(RectTransform));
            topAccent.transform.SetParent(card.transform, false);
            var topAccentRt = topAccent.GetComponent<RectTransform>();
            topAccentRt.anchorMin = new Vector2(0f, 1f);
            topAccentRt.anchorMax = new Vector2(1f, 1f);
            topAccentRt.pivot = new Vector2(0.5f, 1f);
            topAccentRt.anchoredPosition = Vector2.zero;
            topAccentRt.sizeDelta = new Vector2(0f, 4f);
            var topAccentImg = topAccent.AddComponent<UnityEngine.UI.Image>();
            topAccentImg.color = new Color(0f, 1f, 0.8f, 0.95f); // Bright Cyan-Mint

            // Title Text: T Y P E S T R I K E (No Subtitle per user request)
            var titleGO = new GameObject("WelcomeTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGO.transform.SetParent(card.transform, false);

            var titleRt = titleGO.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -38f);
            titleRt.sizeDelta = new Vector2(900f, 95f);

            var titleTmp = titleGO.GetComponent<TextMeshProUGUI>();
            titleTmp.text = "<size=60><cspace=0.25em><color=#00FFFF><b>TYPESTRIKE</b></color></cspace></size>\n<size=13><color=#00FFAA>-----------------  <color=#FFAA00>+</color>  -----------------</color></size>";
            titleTmp.alignment = TextAlignmentOptions.Center;

            // Directives & Controls Body Block (Left-Aligned with Badges)
            var bodyGO = new GameObject("WelcomeBody", typeof(RectTransform), typeof(TextMeshProUGUI));
            bodyGO.transform.SetParent(card.transform, false);

            var bodyRt = bodyGO.GetComponent<RectTransform>();
            bodyRt.anchorMin = new Vector2(0.5f, 0.5f);
            bodyRt.anchorMax = new Vector2(0.5f, 0.5f);
            bodyRt.pivot = new Vector2(0.5f, 0.5f);
            bodyRt.anchoredPosition = new Vector2(0f, 22f);
            bodyRt.sizeDelta = new Vector2(880f, 340f);

            var bodyTmp = bodyGO.GetComponent<TextMeshProUGUI>();
            bodyTmp.fontSize = 20;
            bodyTmp.lineSpacing = 10;
            bodyTmp.alignment = TextAlignmentOptions.Left;
            bodyTmp.color = Color.white;
            bodyTmp.text =
                "<align=center><size=16><color=#88CCFF><b>--- TACTICAL PROTOCOLS ---</b></color></size></align>\n\n" +
                "  <color=#00FFFF><b>[ TARGET ]</b></color>      Type matching letters to lock-on & fire laser bolts\n" +
                "  <color=#FFAA00><b>[ SHIELD ]</b></color>      Cruisers take damage when Shield is DOWN or Charge is 100%\n" +
                "  <color=#00FF88><b>[ ALLY POD ]</b></color>    Green ships are allies! Protect them; docking restores Hull & Charge\n\n" +
                "<align=center><size=16><color=#88CCFF><b>--- MISSION CONTROLS ---</b></color></size></align>\n\n" +
                "  <color=#FFAA00><b>[ SPACE ]</b></color>       Charge Burst — wipes lower screen (Requires 100% Charge)\n" +
                "  <color=#88CCFF><b>[ BACKSPACE ]</b></color>   Cancel active lock-on   <color=#445566>|</color>   <color=#88CCFF><b>[ ESC ]</b></color> Pause Mission\n" +
                "  <color=#88CCFF><b>[ F1 ]</b></color>          Boolean Shield Protocol guide";

            // Launch Button Pill at Bottom
            var launchPill = new GameObject("LaunchPill", typeof(RectTransform));
            launchPill.transform.SetParent(card.transform, false);
            var launchPillRt = launchPill.GetComponent<RectTransform>();
            launchPillRt.anchorMin = new Vector2(0.5f, 0f);
            launchPillRt.anchorMax = new Vector2(0.5f, 0f);
            launchPillRt.pivot = new Vector2(0.5f, 0f);
            launchPillRt.anchoredPosition = new Vector2(0f, 38f);
            launchPillRt.sizeDelta = new Vector2(640f, 54f);

            var launchPillImg = launchPill.AddComponent<UnityEngine.UI.Image>();
            launchPillImg.color = new Color(0.02f, 0.18f, 0.10f, 0.92f); // Deep translucent emerald

            // Launch Pill Border Line
            var pillBorderLine = new GameObject("TopLine", typeof(RectTransform));
            pillBorderLine.transform.SetParent(launchPill.transform, false);
            var pblRt = pillBorderLine.GetComponent<RectTransform>();
            pblRt.anchorMin = new Vector2(0f, 1f);
            pblRt.anchorMax = new Vector2(1f, 1f);
            pblRt.pivot = new Vector2(0.5f, 1f);
            pblRt.anchoredPosition = Vector2.zero;
            pblRt.sizeDelta = new Vector2(0f, 2f);
            var pblImg = pillBorderLine.AddComponent<UnityEngine.UI.Image>();
            pblImg.color = new Color(0f, 1f, 0.6f, 0.8f);

            var promptGO = new GameObject("LaunchPromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
            promptGO.transform.SetParent(launchPill.transform, false);
            var promptRt = promptGO.GetComponent<RectTransform>();
            promptRt.anchorMin = Vector2.zero;
            promptRt.anchorMax = Vector2.one;
            promptRt.offsetMin = Vector2.zero;
            promptRt.offsetMax = Vector2.zero;

            _launchPromptText = promptGO.GetComponent<TextMeshProUGUI>();
            _launchPromptText.text = "<size=21><cspace=0.12em><color=#00FF88><b>>>   PRESS [ENTER] OR [SPACE] TO START   <<</b></color></cspace></size>";
            _launchPromptText.alignment = TextAlignmentOptions.Center;
        }
    }
}
