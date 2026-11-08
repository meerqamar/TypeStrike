using UnityEngine;
using TypeStrike.Core;

namespace TypeStrike.UI
{
    /// <summary>
    /// Manages overlay screens and modal panels (F1 Help, Pause, Game Over, Victory).
    /// Dispatches UI state toggles and listens to game flow lifecycle events.
    /// </summary>
    public class ScreenController : MonoBehaviour
    {
        public static ScreenController Instance { get; private set; }

        [Header("Modal Panels")]
        [SerializeField] private GameObject helpPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject wonPanel;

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

        /// <summary>
        /// Toggles the Boolean Protocol Help overlay screen on or off (F1 key).
        /// </summary>
        public void ToggleHelpPanel()
        {
            if (helpPanel != null)
            {
                bool newState = !helpPanel.activeSelf;
                helpPanel.SetActive(newState);
                Debug.Log($"[ScreenController] Help Panel toggled: {(newState ? "OPEN" : "CLOSED")}");
            }
        }

        /// <summary>
        /// Explicitly opens or closes the Help Panel.
        /// </summary>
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
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
            }
        }

        private void HandleGameWon()
        {
            if (wonPanel != null)
            {
                wonPanel.SetActive(true);
            }
        }
    }
}
