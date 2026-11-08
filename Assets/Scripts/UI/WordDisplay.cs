using TMPro;
using UnityEngine;

namespace TypeStrike.UI
{
    /// <summary>
    /// Displays an enemy ship's word using TextMeshPro (TMP_Text) with rich text coloring.
    /// Highlights correctly typed letters in typedColor and remaining letters in remainingColor.
    /// Compatible with both TextMeshPro (world-space) and TextMeshProUGUI (UI).
    /// </summary>
    public class WordDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text textComponent;
        [SerializeField] private Color typedColor = new Color(0.2f, 1f, 0.4f); // Bright green
        [SerializeField] private Color remainingColor = Color.white;
        [SerializeField] private Color lockedColor = new Color(1f, 0.85f, 0.2f); // Golden yellow

        private bool _isLocked;

        private void Awake()
        {
            if (textComponent == null)
            {
                textComponent = GetComponent<TMP_Text>();
            }
        }

        /// <summary>
        /// Sets the word initially in remainingColor.
        /// </summary>
        public void SetWord(string word)
        {
            if (textComponent == null || string.IsNullOrEmpty(word))
                return;

            string colorHex = ColorUtility.ToHtmlStringRGB(remainingColor);
            textComponent.text = $"<color=#{colorHex}>{word}</color>";
        }

        /// <summary>
        /// Pure static helper that generates rich text markup without requiring a MonoBehaviour instance.
        /// Formats typed characters in typedHex and remaining characters in remainingHex.
        /// </summary>
        public static string BuildProgressMarkup(string word, int typedCount, string typedHex, string remainingHex)
        {
            if (string.IsNullOrEmpty(word))
                return string.Empty;

            int clamped = Mathf.Clamp(typedCount, 0, word.Length);
            string typedPart = word.Substring(0, clamped);
            string remainingPart = word.Substring(clamped);

            return $"<color=#{typedHex}>{typedPart}</color><color=#{remainingHex}>{remainingPart}</color>";
        }

        /// <summary>
        /// Formats the word using rich text tags to color typed characters vs remaining characters.
        /// </summary>
        public void UpdateProgress(string word, int typedCount)
        {
            if (textComponent == null || string.IsNullOrEmpty(word))
                return;

            string typedHex = ColorUtility.ToHtmlStringRGB(typedColor);
            string remainingHex = ColorUtility.ToHtmlStringRGB(remainingColor);

            textComponent.text = BuildProgressMarkup(word, typedCount, typedHex, remainingHex);

            // Punch scale feedback on keystroke for tactile arcade feel
            transform.localScale = Vector3.one * 1.25f;
        }

        private void Update()
        {
            // Smoothly ease back to default scale after keystroke punch
            if (transform.localScale.x > 1.0f)
            {
                transform.localScale = Vector3.MoveTowards(transform.localScale, Vector3.one, Time.deltaTime * 3f);
            }
        }

        /// <summary>
        /// Visual indicator when this ship is locked on by the player.
        /// </summary>
        public void SetLocked(bool isLocked)
        {
            _isLocked = isLocked;
        }
    }
}
