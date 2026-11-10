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
        private TextMeshProUGUI[] _debriefValueTexts;
        private TextMeshProUGUI _launchPromptText;
        private TextMeshProUGUI _debriefPromptText;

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
                if (_debriefPromptText != null)
                {
                    _debriefPromptText.alpha = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 4.5f);
                }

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
                _debriefTitleText.text = isVictory
                    ? "<size=34><cspace=0.15em><color=#00FF88><b>MISSION ACCOMPLISHED</b></color></cspace></size>\n<size=15><color=#88FFBB>ALL SECTORS SECURED</color></size>"
                    : "<size=34><cspace=0.15em><color=#FF1493><b>GAME OVER</b></color></cspace></size>\n<size=15><color=#FF66B2>BASE DEFENSES BREACHED</color></size>";
            }

            if (_debriefValueTexts != null && _debriefValueTexts.Length >= 6)
            {
                _debriefValueTexts[0].text = $": {score:D5}";
                _debriefValueTexts[1].text = $": WAVE {wave}";
                _debriefValueTexts[2].text = $": {wpm} WPM";
                _debriefValueTexts[3].text = $": {acc:F1}%";
                _debriefValueTexts[4].text = $": {correctLetters}";
                _debriefValueTexts[5].text = $": {typos}";
            }
        }

        private void CreateRuntimeDebriefPanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            gameOverPanel = new GameObject("GameOverModalPanel", typeof(RectTransform));
            gameOverPanel.transform.SetParent(canvas.transform, false);

            var rt = gameOverPanel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bgImg = gameOverPanel.AddComponent<UnityEngine.UI.Image>();
            bgImg.color = new Color(0.015f, 0.025f, 0.06f, 0.94f);

            CreateCyberpunkCardShell(gameOverPanel, "GAME OVER", "MISSION DEBRIEF",
                out Transform leftCol, out Transform rightCol, out _debriefPromptText, out _debriefTitleText);

            _debriefPromptText.text = "<size=17><cspace=0.1em><color=#FF66B2>[ENTER / SPACE]</color> <color=#FFFFFF><b>RESTART MISSION</b></color>   <color=#445566>|</color>   <color=#FF66B2>[ESC]</color> <color=#FFFFFF><b>QUIT</b></color></cspace></size>";

            // Left Column Action Tiles
            CreateActionTile(leftCol, 0, "RESTART", "[ ENTER / SPACE ]", isHighlighted: true);
            CreateActionTile(leftCol, 1, "MAIN MENU", "[ ESC KEY ]", isHighlighted: false);

            // Right Column Stats Rows (Matching Image 1)
            string[] labels = new string[]
            {
                "Total Score Achieved",
                "Sectors Completed",
                "Typing Speed (WPM)",
                "Accuracy Percentage",
                "Total Letters Typed",
                "Total Typos Recorded"
            };

            _debriefValueTexts = new TextMeshProUGUI[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                CreateStripedRow(rightCol, i, labels[i], "0", out _debriefValueTexts[i]);
            }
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
            bgImg.color = new Color(0.015f, 0.025f, 0.06f, 0.94f);

            CreateCyberpunkCardShell(helpPanel, "SHIELD PROTOCOL", "BOOLEAN VERIFICATION GUIDE",
                out Transform leftCol, out Transform rightCol, out TextMeshProUGUI footerPrompt, out _);

            footerPrompt.text = "<size=17><cspace=0.1em><color=#FF66B2>[F1]</color> <color=#FFFFFF><b>CLOSE OVERLAY</b></color></cspace></size>";

            CreateActionTile(leftCol, 0, "BOOLEAN PROTOCOL", "[ ACTIVE ]", isHighlighted: true);
            CreateActionTile(leftCol, 1, "CLOSE", "[ F1 KEY ]", isHighlighted: false);

            var rules = new (string label, string val)[]
            {
                ("Rule 1: Vulnerable(S, C)", "!S || C (Damaged when Shield is DOWN or Charge is 100%)"),
                ("Rule 2: SpawnAllowed(F, B)", "!F && !B (Spawns allowed when screen not full and no Boss)"),
                ("Rule 3: NoPenalty(W, A)", "!W || !A (Escort pods are green allies! Let them dock)"),
                ("Special: Charge Burst", "[SPACE] kills lower-screen enemies at 100% Charge"),
                ("Special: Cancel Lock", "[BACKSPACE] releases current locked-on target"),
                ("Return to Game", "[F1] toggles this protocol guide overlay")
            };

            for (int i = 0; i < rules.Length; i++)
            {
                CreateStripedRow(rightCol, i, rules[i].label, rules[i].val, out _);
            }
        }

        private void CreateRuntimeWelcomePanel()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            welcomePanel = new GameObject("WelcomeModalPanel", typeof(RectTransform));
            welcomePanel.transform.SetParent(canvas.transform, false);

            var rt = welcomePanel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bgImg = welcomePanel.AddComponent<UnityEngine.UI.Image>();
            bgImg.color = new Color(0.015f, 0.025f, 0.06f, 0.94f);

            CreateCyberpunkCardShell(welcomePanel, "MAIN MENU", "TYPESTRIKE // MISSION BRIEFING",
                out Transform leftCol, out Transform rightCol, out _launchPromptText, out _);

            _launchPromptText.text = "<size=17><cspace=0.1em><color=#FF66B2>[ENTER / SPACE]</color> <color=#FFFFFF><b>LAUNCH MISSION</b></color>   <color=#445566>|</color>   <color=#FF66B2>[ESC]</color> <color=#FFFFFF><b>PAUSE</b></color></cspace></size>";

            // Left Column Action Tiles (Matching Image 1 & 2)
            CreateActionTile(leftCol, 0, "LAUNCH MISSION", "[ ENTER / SPACE ]", isHighlighted: true);
            CreateActionTile(leftCol, 1, "SHIELD PROTOCOL", "[ F1 KEY ]", isHighlighted: false);
            CreateActionTile(leftCol, 2, "PAUSE MISSION", "[ ESC KEY ]", isHighlighted: false);

            // Right Column Tactical Directives Rows (Matching Image 1)
            var rows = new (string label, string val)[]
            {
                ("Targeting System", "Type descending enemy words to engage"),
                ("Boolean Protocol", "Cruisers vulnerable when S=0 OR C=100%"),
                ("Allied Escort Pods", "Green pods! Protect them to gain Hull & +30 Charge"),
                ("Charge Burst [SPACE]", "Destroys lower-screen ships (Needs 100% Charge)"),
                ("Base Defense Line", "Protect bottom laser barrier (Hull integrity: 8)"),
                ("Lock-On Control", "[BACKSPACE] cancel lock  |  [ESC] pause mission")
            };

            for (int i = 0; i < rows.Length; i++)
            {
                CreateStripedRow(rightCol, i, rows[i].label, rows[i].val, out _);
            }
        }

        private void AddSlantedStripes(Transform parent, Vector2 position)
        {
            var stripesContainer = new GameObject("SlantedStripes", typeof(RectTransform));
            stripesContainer.transform.SetParent(parent, false);
            var scRt = stripesContainer.GetComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0f, 1f);
            scRt.anchorMax = new Vector2(0f, 1f);
            scRt.pivot = new Vector2(0f, 1f);
            scRt.anchoredPosition = position;

            for (int i = 0; i < 4; i++)
            {
                var stripe = new GameObject($"Stripe_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                stripe.transform.SetParent(stripesContainer.transform, false);
                var srt = stripe.GetComponent<RectTransform>();
                srt.sizeDelta = new Vector2(16f, 70f);
                srt.anchoredPosition = new Vector2(i * 24f, 0f);
                srt.localRotation = Quaternion.Euler(0f, 0f, -30f);

                var img = stripe.GetComponent<UnityEngine.UI.Image>();
                img.color = new Color(1f, 0.08f, 0.55f, 0.85f); // Hot Neon Pink
            }
        }

        private GameObject CreateCyberpunkCardShell(GameObject rootPanel, string titleText, string subtitleText,
            out Transform leftCol, out Transform rightCol, out TextMeshProUGUI footerText, out TextMeshProUGUI headerTitleText)
        {
            // Outer Glowing Hot Pink Frame
            var frame = new GameObject("CyberpunkFrame", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            frame.transform.SetParent(rootPanel.transform, false);
            var frameRt = frame.GetComponent<RectTransform>();
            frameRt.sizeDelta = new Vector2(1184f, 644f);
            frameRt.anchoredPosition = new Vector2(0f, -10f);
            var frameImg = frame.GetComponent<UnityEngine.UI.Image>();
            frameImg.color = new Color(1f, 0.05f, 0.55f, 0.65f); // Neon Hot Pink Glow Border

            // Inner Card Container
            var card = new GameObject("MainCard", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            card.transform.SetParent(frame.transform, false);
            var cardRt = card.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(1180f, 640f);
            cardRt.anchoredPosition = Vector2.zero;
            var cardImg = card.GetComponent<UnityEngine.UI.Image>();
            cardImg.color = new Color(0.04f, 0.06f, 0.10f, 0.94f); // Deep obsidian slate glass

            // Top Hot-Pink Solid Neon Bar
            var topBar = new GameObject("TopNeonBar", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            topBar.transform.SetParent(card.transform, false);
            var topBarRt = topBar.GetComponent<RectTransform>();
            topBarRt.anchorMin = new Vector2(0f, 1f);
            topBarRt.anchorMax = new Vector2(1f, 1f);
            topBarRt.pivot = new Vector2(0.5f, 1f);
            topBarRt.anchoredPosition = Vector2.zero;
            topBarRt.sizeDelta = new Vector2(0f, 4f);
            var topBarImg = topBar.GetComponent<UnityEngine.UI.Image>();
            topBarImg.color = new Color(1f, 0.10f, 0.60f, 0.98f);

            // Add Slanted Racing Stripes in Top-Left Corner (Exact Image 1 & 2)
            AddSlantedStripes(card.transform, new Vector2(35f, -24f));

            // Top-Right Glowing Sci-Fi Header (Exact Image 1 & 2)
            var headerGO = new GameObject("HeaderTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            headerGO.transform.SetParent(card.transform, false);
            var headerRt = headerGO.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(1f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(1f, 1f);
            headerRt.anchoredPosition = new Vector2(-40f, -24f);
            headerRt.sizeDelta = new Vector2(650f, 80f);

            headerTitleText = headerGO.GetComponent<TextMeshProUGUI>();
            headerTitleText.alignment = TextAlignmentOptions.Right;
            headerTitleText.text = $"<size=34><cspace=0.15em><color=#FFFFFF><b>{titleText}</b></color></cspace></size>\n<size=15><color=#FF44AA>{subtitleText}</color></size>";

            // Left Column (Action Buttons / Tiles - Width 300)
            var leftGO = new GameObject("LeftColumn", typeof(RectTransform));
            leftGO.transform.SetParent(card.transform, false);
            var leftRt = leftGO.GetComponent<RectTransform>();
            leftRt.anchorMin = new Vector2(0f, 0.5f);
            leftRt.anchorMax = new Vector2(0f, 0.5f);
            leftRt.pivot = new Vector2(0f, 0.5f);
            leftRt.anchoredPosition = new Vector2(40f, -15f);
            leftRt.sizeDelta = new Vector2(300f, 440f);
            leftCol = leftGO.transform;

            // Right Column (Striped Rows - Width 760)
            var rightGO = new GameObject("RightColumn", typeof(RectTransform));
            rightGO.transform.SetParent(card.transform, false);
            var rightRt = rightGO.GetComponent<RectTransform>();
            rightRt.anchorMin = new Vector2(1f, 0.5f);
            rightRt.anchorMax = new Vector2(1f, 0.5f);
            rightRt.pivot = new Vector2(1f, 0.5f);
            rightRt.anchoredPosition = new Vector2(-40f, -15f);
            rightRt.sizeDelta = new Vector2(760f, 440f);
            rightCol = rightGO.transform;

            // Bottom-Right Footer Prompt
            var footerGO = new GameObject("FooterPrompt", typeof(RectTransform), typeof(TextMeshProUGUI));
            footerGO.transform.SetParent(card.transform, false);
            var footerRt = footerGO.GetComponent<RectTransform>();
            footerRt.anchorMin = new Vector2(1f, 0f);
            footerRt.anchorMax = new Vector2(1f, 0f);
            footerRt.pivot = new Vector2(1f, 0f);
            footerRt.anchoredPosition = new Vector2(-40f, 20f);
            footerRt.sizeDelta = new Vector2(650f, 40f);

            footerText = footerGO.GetComponent<TextMeshProUGUI>();
            footerText.alignment = TextAlignmentOptions.Right;

            return card;
        }

        private void CreateStripedRow(Transform parent, int rowIndex, string label, string value, out TextMeshProUGUI valTmpOut)
        {
            var rowGO = new GameObject($"Row_{rowIndex}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            rowGO.transform.SetParent(parent, false);

            var rt = rowGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -rowIndex * 68f);
            rt.sizeDelta = new Vector2(0f, 56f);

            var img = rowGO.GetComponent<UnityEngine.UI.Image>();
            // Alternating striped translucent row backgrounds matching Image 1
            img.color = rowIndex % 2 == 0 
                ? new Color(0.08f, 0.11f, 0.18f, 0.70f) 
                : new Color(0.05f, 0.07f, 0.12f, 0.45f);

            // Left Label (Neon Pink)
            var labelGO = new GameObject("LabelText", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGO.transform.SetParent(rowGO.transform, false);
            var labelRt = labelGO.GetComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(0.46f, 1f);
            labelRt.offsetMin = new Vector2(18f, 0f);
            labelRt.offsetMax = Vector2.zero;

            var labelTmp = labelGO.GetComponent<TextMeshProUGUI>();
            labelTmp.fontSize = 20;
            labelTmp.fontStyle = FontStyles.Bold;
            labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
            labelTmp.text = $"<color=#FF77CC>{label}</color>";

            // Right Value (Crisp White)
            var valGO = new GameObject("ValueText", typeof(RectTransform), typeof(TextMeshProUGUI));
            valGO.transform.SetParent(rowGO.transform, false);
            var valRt = valGO.GetComponent<RectTransform>();
            valRt.anchorMin = new Vector2(0.46f, 0f);
            valRt.anchorMax = new Vector2(1f, 1f);
            valRt.offsetMin = Vector2.zero;
            valRt.offsetMax = new Vector2(-18f, 0f);

            valTmpOut = valGO.GetComponent<TextMeshProUGUI>();
            valTmpOut.fontSize = 19;
            valTmpOut.alignment = TextAlignmentOptions.MidlineLeft;
            valTmpOut.text = $"<color=#FFFFFF>: {value}</color>";
        }

        private void CreateActionTile(Transform parent, int tileIndex, string primaryText, string secondaryText, bool isHighlighted)
        {
            var tileGO = new GameObject($"Tile_{tileIndex}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            tileGO.transform.SetParent(parent, false);

            var rt = tileGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -tileIndex * 110f);
            rt.sizeDelta = new Vector2(0f, 88f);

            var img = tileGO.GetComponent<UnityEngine.UI.Image>();
            img.color = isHighlighted
                ? new Color(0.18f, 0.05f, 0.16f, 0.90f) // Highlighted magenta tint
                : new Color(0.06f, 0.08f, 0.14f, 0.70f);

            // Glowing neon pink top accent bar on highlighted tile
            if (isHighlighted)
            {
                var accent = new GameObject("TileAccent", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                accent.transform.SetParent(tileGO.transform, false);
                var art = accent.GetComponent<RectTransform>();
                art.anchorMin = new Vector2(0f, 1f);
                art.anchorMax = new Vector2(1f, 1f);
                art.pivot = new Vector2(0.5f, 1f);
                art.anchoredPosition = Vector2.zero;
                art.sizeDelta = new Vector2(0f, 4f);
                var aimg = accent.GetComponent<UnityEngine.UI.Image>();
                aimg.color = new Color(1f, 0.08f, 0.58f, 0.98f);
            }

            var textGO = new GameObject("TileText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGO.transform.SetParent(tileGO.transform, false);
            var trt = textGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(16f, 0f);
            trt.offsetMax = new Vector2(-16f, 0f);

            var tmp = textGO.GetComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.text = $"<size=22><color=#FFFFFF><b>{primaryText}</b></color></size>\n<size=13><color={(isHighlighted ? "#FF66B2" : "#88AACC")}>{secondaryText}</color></size>";
        }
    }
}
