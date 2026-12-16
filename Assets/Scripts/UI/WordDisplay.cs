using TMPro;
using UnityEngine;

namespace TypeStrike.UI
{
    /// <summary>
    /// Displays an enemy ship's word using TextMeshPro (TMP_Text) with rich text coloring,
    /// a sleek translucent cosmic pill backdrop, and distinct lock-on highlight feedback.
    /// </summary>
    public class WordDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text textComponent;
        [SerializeField] private Color typedColor = new Color(0.36f, 0.90f, 0.63f);   // Mint Green
        [SerializeField] private Color remainingColor = Color.white;
        [SerializeField] private Color lockedColor = new Color(1f, 0.82f, 0.40f);     // Warm Gold

        private bool _isLocked;
        private bool _isAlly;
        private string _currentWord;
        private int _typedCount;
        private SpriteRenderer _backdropRenderer;
        private Texture2D _backdropTexture;
        private Sprite _backdropSprite;
        private static TMP_FontAsset s_wordFont;

        private void Awake()
        {
            if (textComponent == null)
            {
                textComponent = GetComponent<TMP_Text>();
            }

            if (textComponent != null)
            {
                if (s_wordFont == null)
                {
                    s_wordFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF");
                }
                if (s_wordFont != null)
                {
                    textComponent.font = s_wordFont;
                }

                // Crisp, compact word sizing proportional to the ship sprite
                textComponent.fontSize = 2.65f;
                textComponent.fontStyle = FontStyles.Bold;
                textComponent.characterSpacing = 1.5f;
                textComponent.alignment = TextAlignmentOptions.Center;

                var mr = textComponent.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sortingOrder = 55;
                }

                // Snug right above the ship so word and ship clearly belong together
                if (!(textComponent is TextMeshProUGUI))
                {
                    transform.localPosition = new Vector3(0f, 0.52f, 0f);
                }
            }

            EnsureWordBackdrop();
        }

        private void OnDestroy()
        {
            if (_backdropTexture != null)
            {
                Destroy(_backdropTexture);
            }
        }

        private void EnsureWordBackdrop()
        {
            if (textComponent == null || textComponent is TextMeshProUGUI)
                return;

            var existing = transform.Find("WordPillBackdrop");
            if (existing != null)
            {
                _backdropRenderer = existing.GetComponent<SpriteRenderer>();
                return;
            }

            var bg = new GameObject("WordPillBackdrop");
            bg.transform.SetParent(transform, false);
            bg.transform.localPosition = new Vector3(0f, 0f, 0.05f);

            _backdropRenderer = bg.AddComponent<SpriteRenderer>();
            _backdropRenderer.sprite = CreateBackdropSprite();
            _backdropRenderer.drawMode = SpriteDrawMode.Sliced;
            _backdropRenderer.size = new Vector2(1.05f, 0.30f);
            _backdropRenderer.color = new Color(0.06f, 0.04f, 0.20f, 0.80f);
            _backdropRenderer.sortingOrder = 50;
        }

        /// <summary>
        /// Sets the word initially in remainingColor.
        /// </summary>
        public void SetWord(string word)
        {
            _currentWord = word;
            _typedCount = 0;
            _isLocked = false;

            if (textComponent == null || string.IsNullOrEmpty(word))
                return;

            UpdateBackdropSize(word);
            ApplyLockVisual();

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
            _currentWord = word;
            _typedCount = typedCount;

            if (textComponent == null || string.IsNullOrEmpty(word))
                return;

            string typedHex = ColorUtility.ToHtmlStringRGB(typedColor);
            Color activeRemaining = _isLocked ? lockedColor : remainingColor;
            string remainingHex = ColorUtility.ToHtmlStringRGB(activeRemaining);

            textComponent.text = BuildProgressMarkup(word, typedCount, typedHex, remainingHex);

            // Subtle tactile punch scale feedback on keystroke
            transform.localScale = Vector3.one * 1.14f;
        }

        private void Update()
        {
            float targetScale = _isLocked ? 1.08f : 1.0f;
            if (Mathf.Abs(transform.localScale.x - targetScale) > 0.005f)
            {
                float next = Mathf.MoveTowards(transform.localScale.x, targetScale, Time.deltaTime * 3.5f);
                transform.localScale = new Vector3(next, next, 1f);
            }
        }

        /// <summary>
        /// Visual indicator when this ship is locked on by the player.
        /// </summary>
        public void SetLocked(bool isLocked)
        {
            _isLocked = isLocked;
            ApplyLockVisual();

            if (!string.IsNullOrEmpty(_currentWord))
            {
                UpdateProgress(_currentWord, _typedCount);
            }
        }

        /// <summary>
        /// Configures this word display as a friendly Escort Pod (green word + emerald backdrop per Proposal Sec 1.5).
        /// </summary>
        public void SetAllyStyle(bool isAlly)
        {
            _isAlly = isAlly;
            if (_isAlly)
            {
                remainingColor = new Color(0.30f, 0.96f, 0.62f); // Bright Allied Emerald Green
                lockedColor = new Color(1f, 0.42f, 0.54f);       // Warning Crimson if player starts typing an ally!
                typedColor = new Color(1f, 0.25f, 0.40f);
            }
            ApplyLockVisual();
            if (!string.IsNullOrEmpty(_currentWord))
            {
                UpdateProgress(_currentWord, _typedCount);
            }
        }

        private void ApplyLockVisual()
        {
            if (_backdropRenderer != null)
            {
                if (_isAlly)
                {
                    _backdropRenderer.color = _isLocked
                        ? new Color(0.42f, 0.06f, 0.14f, 0.94f)
                        : new Color(0.04f, 0.24f, 0.16f, 0.86f);
                }
                else
                {
                    _backdropRenderer.color = _isLocked
                        ? new Color(0.11f, 0.08f, 0.36f, 0.94f)
                        : new Color(0.06f, 0.04f, 0.20f, 0.80f);
                }
            }
        }

        private void UpdateBackdropSize(string word)
        {
            if (_backdropRenderer == null || string.IsNullOrEmpty(word))
                return;

            float width = Mathf.Max(0.82f, word.Length * 0.145f + 0.28f);
            _backdropRenderer.size = new Vector2(width, 0.30f);
        }

        private Sprite CreateBackdropSprite()
        {
            if (_backdropSprite != null) return _backdropSprite;

            const int size = 64;
            const float radius = 16f;
            _backdropTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = (size - 1f) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) - (half - radius);
                    float dy = Mathf.Abs(y - half) - (half - radius);
                    float dist = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                                 + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    _backdropTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            _backdropTexture.Apply();

            _backdropSprite = Sprite.Create(
                _backdropTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(18, 18, 18, 18)
            );
            return _backdropSprite;
        }
    }
}
