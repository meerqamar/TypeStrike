using System;
using UnityEngine;
using TMPro;
using TypeStrike.Logic;
using TypeStrike.Player;

namespace TypeStrike.Enemies
{
    /// <summary>
    /// Shielded Cruiser: heavy warship equipped with a Boolean energy shield.
    /// Implements Rule 1: Vulnerable(S, C) = !S || C per Proposal & CRC Card #12.
    /// Owns a ShieldController (3.0s UP / 1.5s DOWN), renders a glowing shield bubble
    /// and a clear LOCKED / EXPOSED vulnerability indicator above the ship.
    /// </summary>
    public class ShieldedCruiser : EnemyShip
    {
        public const int DefaultBaseDamage = 1;
        public const int DefaultScoreValue = 100;

        public override int BaseDamage => DefaultBaseDamage;
        public override int ScoreValue => DefaultScoreValue;

        [Header("Shield System")]
        [SerializeField] private ShieldController shieldController;

        private SpriteRenderer _shieldBubbleRenderer;
        private TextMeshPro _statusIndicator;
        private float _absorbFlashTimer;
        private static Sprite s_shieldBubbleSprite;
        private static TMP_FontAsset s_indicatorFont;

        /// <summary>
        /// Raised when an absorbed hit occurs on a non-vulnerable shielded cruiser.
        /// Triggers combo drop (-1 step) and RelayAI hint mechanics.
        /// </summary>
        public static event Action OnShotAbsorbed;

        public bool IsShieldUp => shieldController != null && shieldController.IsShieldUp;
        public bool IsPlayerCharged => ChargeMeter.Instance != null && ChargeMeter.Instance.IsCharged;

        /// <summary>
        /// Boolean Shield Protocol Rule 1: NOT(S && !C) == !S || C.
        /// Ship is vulnerable if shield is DOWN OR player has full 100% Charge.
        /// Must always delegate to RuleEvaluator.
        /// </summary>
        public bool IsVulnerable => RuleEvaluator.Vulnerable(IsShieldUp, IsPlayerCharged);

        /// <summary>
        /// Pure static helper for testing Rule 1 evaluation without a scene.
        /// </summary>
        public static bool CheckVulnerability(bool shieldUp, bool charged)
        {
            return RuleEvaluator.Vulnerable(shieldUp, charged);
        }

        private void Awake()
        {
            if (shieldController == null)
            {
                shieldController = GetComponent<ShieldController>();
                if (shieldController == null)
                {
                    shieldController = gameObject.AddComponent<ShieldController>();
                }
            }

            CreateShieldVisuals();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (shieldController != null)
            {
                shieldController.OnShieldChanged += HandleShieldChanged;
            }
            ChargeMeter.OnChargeChanged += HandleChargeChanged;
            RefreshShieldVisuals();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (shieldController != null)
            {
                shieldController.OnShieldChanged -= HandleShieldChanged;
            }
            ChargeMeter.OnChargeChanged -= HandleChargeChanged;
        }

        protected override void Update()
        {
            base.Update();
            if (!IsAlive) return;

            if (_absorbFlashTimer > 0f)
            {
                _absorbFlashTimer = Mathf.Max(0f, _absorbFlashTimer - Time.deltaTime);
                if (_shieldBubbleRenderer != null)
                {
                    float pulse = 1.0f + 0.18f * (_absorbFlashTimer / 0.35f);
                    _shieldBubbleRenderer.transform.localScale = Vector3.one * pulse;
                }
                if (_absorbFlashTimer <= 0f)
                {
                    if (_shieldBubbleRenderer != null) _shieldBubbleRenderer.transform.localScale = Vector3.one;
                    RefreshShieldVisuals();
                }
            }
            else if (_shieldBubbleRenderer != null && _shieldBubbleRenderer.enabled)
            {
                // Subtle living energy hum on active shield bubble
                float hum = 1f + 0.03f * Mathf.Sin(Time.time * 6f);
                _shieldBubbleRenderer.transform.localScale = Vector3.one * hum;
            }
        }

        private void HandleShieldChanged(bool isUp)
        {
            RefreshShieldVisuals();
        }

        private void HandleChargeChanged(int charge)
        {
            RefreshShieldVisuals();
        }

        public override void OnWordCompleted()
        {
            // Evaluate Boolean Shield Rule 1
            if (IsVulnerable)
            {
                // Vulnerable: proceed with normal destruction and award score
                base.OnWordCompleted();
            }
            else
            {
                // NOT Vulnerable: absorb the hit!
                HandleAbsorbedHit();
            }
        }

        private void HandleAbsorbedHit()
        {
            Debug.Log($"[Shielded Cruiser] Shot ABSORBED by Boolean Shield! Rule: !S || C (S={IsShieldUp}, C={IsPlayerCharged})");
            _absorbFlashTimer = 0.35f;

            if (_shieldBubbleRenderer != null)
            {
                _shieldBubbleRenderer.color = new Color(1f, 0.35f, 0.50f, 0.95f);
            }
            if (_statusIndicator != null)
            {
                _statusIndicator.text = "<color=#FF4D6D>SHIELD BLOCKED</color>";
            }

            OnShotAbsorbed?.Invoke();

            // Reset word progress display on ship
            if (WordDisplayComponent != null && !string.IsNullOrEmpty(Word))
            {
                WordDisplayComponent.SetWord(Word);
            }
        }

        private void CreateShieldVisuals()
        {
            // 1. Glowing procedural shield energy bubble around the cruiser
            var bubbleGO = new GameObject("ShieldBubble");
            bubbleGO.transform.SetParent(transform, false);
            bubbleGO.transform.localPosition = Vector3.zero;
            _shieldBubbleRenderer = bubbleGO.AddComponent<SpriteRenderer>();
            _shieldBubbleRenderer.sprite = GetShieldBubbleSprite();
            _shieldBubbleRenderer.sortingOrder = 40;

            // 2. Crisp compact vulnerability status badge above word pill
            var badgeGO = new GameObject("VulnerabilityBadge");
            badgeGO.transform.SetParent(transform, false);
            badgeGO.transform.localPosition = new Vector3(0f, 0.80f, 0f);
            _statusIndicator = badgeGO.AddComponent<TextMeshPro>();

            if (s_indicatorFont == null)
            {
                s_indicatorFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF");
            }
            if (s_indicatorFont != null)
            {
                _statusIndicator.font = s_indicatorFont;
            }
            _statusIndicator.fontSize = 1.65f;
            _statusIndicator.fontStyle = FontStyles.Bold;
            _statusIndicator.characterSpacing = 2f;
            _statusIndicator.alignment = TextAlignmentOptions.Center;

            var mr = _statusIndicator.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 56;

            RefreshShieldVisuals();
        }

        private void RefreshShieldVisuals()
        {
            bool shieldUp = IsShieldUp;
            bool charged = IsPlayerCharged;
            bool vulnerable = IsVulnerable;

            if (_shieldBubbleRenderer != null)
            {
                _shieldBubbleRenderer.enabled = shieldUp;
                if (shieldUp)
                {
                    // Gold tint when player's 100% Charge can pierce the shield; bright cyan-blue when locked
                    _shieldBubbleRenderer.color = charged
                        ? new Color(1f, 0.82f, 0.30f, 0.72f)
                        : new Color(0.20f, 0.78f, 1f, 0.80f);
                }
            }

            if (_statusIndicator != null)
            {
                if (!vulnerable)
                {
                    _statusIndicator.text = "<color=#FF5A7A>LOCKED</color>";
                }
                else if (shieldUp && charged)
                {
                    _statusIndicator.text = "<color=#FFD166>EXPOSED (CHARGE)</color>";
                }
                else
                {
                    _statusIndicator.text = "<color=#4CF2A8>EXPOSED</color>";
                }
            }
        }

        private static Sprite GetShieldBubbleSprite()
        {
            if (s_shieldBubbleSprite != null) return s_shieldBubbleSprite;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float center = (size - 1) * 0.5f;
            float outerR = size * 0.47f;
            float innerR = size * 0.38f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    float alpha = 0f;
                    if (dist <= outerR)
                    {
                        // Soft translucent interior + crisp bright energy ring at rim
                        float fill = 0.14f * (1f - Mathf.Clamp01((outerR - dist) / outerR));
                        float ring = 0f;
                        if (dist >= innerR)
                        {
                            float t = (dist - innerR) / (outerR - innerR);
                            ring = Mathf.Sin(t * Mathf.PI);
                        }
                        alpha = Mathf.Clamp01(fill + ring * 0.92f);
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            s_shieldBubbleSprite = Sprite.Create(
                tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 115f
            );
            return s_shieldBubbleSprite;
        }
    }
}
