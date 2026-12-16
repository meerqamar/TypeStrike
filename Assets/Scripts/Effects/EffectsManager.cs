using System.Collections.Generic;
using UnityEngine;
using TypeStrike.Enemies;

namespace TypeStrike.Effects
{
    /// <summary>
    /// Pure C# calculations for visual juice and screen shake parameters.
    /// Contains zero UnityEngine dependencies for 100% unit testability in EditMode.
    /// </summary>
    public static class ScreenShakeLogic
    {
        public const float BaseShakeDuration = 0.25f;
        public const float FriendlyFireDuration = 0.4f;
        public const float FriendlyFireMagnitude = 0.35f;

        public static float CalculateShakeMagnitude(int damage)
        {
            if (damage <= 0) return 0f;
            return Mathf.Clamp(damage * 0.15f, 0.1f, 0.5f);
        }

        public static bool IsShakeActive(float elapsed, float duration) =>
            elapsed < duration;

        public static Vector3 CalculateOffset(float magnitude, float unitX, float unitY) =>
            new Vector3(unitX * magnitude, unitY * magnitude, 0f);
    }

    /// <summary>
    /// Central manager for visual feedback, screen shake, and space atmosphere.
    /// Generates deep space backdrop, smooth parallax scrolling starfield, and tactile explosion debris.
    /// </summary>
    public class EffectsManager : MonoBehaviour
    {
        public static EffectsManager Instance { get; private set; }

        [Header("Camera & Visuals")]
        [SerializeField] private Camera targetCamera;

        private Vector3 _originalCamPos;
        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeMagnitude;
        private bool _isShaking;

        private const string ScreenShakeKey = "TypeStrike_ScreenShake";
        public bool ScreenShakeEnabled { get; private set; } = true;

        // Parallax starfield tracking
        private Transform[] _stars;
        private float[] _starSpeeds;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ScreenShakeEnabled = PlayerPrefs.GetInt(ScreenShakeKey, 1) == 1;

            if (targetCamera == null)
            {
                targetCamera = Camera.main ?? FindAnyObjectByType<Camera>();
            }

            if (targetCamera != null)
            {
                _originalCamPos = targetCamera.transform.position;
            }

            SetupSpaceAtmosphere();
        }

        private void SetupSpaceAtmosphere()
        {
            if (targetCamera != null)
            {
                targetCamera.backgroundColor = new Color(0.03f, 0.04f, 0.08f, 1f); // Deep Space Dark Navy
                targetCamera.clearFlags = CameraClearFlags.SolidColor;
            }

            // Create persistent dark space backdrop with parallax scrolling stars
            var existingBg = GameObject.Find("SpaceBackdrop");
            if (existingBg == null)
            {
                var bg = new GameObject("SpaceBackdrop");
                bg.transform.position = new Vector3(0f, 0f, 10f);
                bg.transform.localScale = new Vector3(45f, 30f, 1f);

                var sr = bg.AddComponent<SpriteRenderer>();
                var tex = Texture2D.whiteTexture;
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                sr.color = new Color(0.035f, 0.045f, 0.09f, 1f); // Deep Space Navy
                sr.sortingOrder = -100;

                // Create parallax scrolling starfield
                var starsContainer = new GameObject("Starfield");
                starsContainer.transform.SetParent(bg.transform, false);

                int starCount = 60;
                _stars = new Transform[starCount];
                _starSpeeds = new float[starCount];

                for (int i = 0; i < starCount; i++)
                {
                    var star = new GameObject($"Star_{i}");
                    star.transform.SetParent(starsContainer.transform);

                    float x = Random.Range(-0.48f, 0.48f);
                    float y = Random.Range(-0.48f, 0.48f);
                    star.transform.localPosition = new Vector3(x, y, -0.1f);

                    float size = Random.Range(0.005f, 0.018f);
                    star.transform.localScale = new Vector3(size, size, 1f);

                    var starSr = star.AddComponent<SpriteRenderer>();
                    starSr.sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));

                    // Near stars are brighter and move faster; distant stars are dimmer and slower
                    float depthRatio = Random.Range(0.3f, 1.0f);
                    starSr.color = new Color(1f, 1f, 1f, depthRatio * 0.85f);
                    starSr.sortingOrder = -90;

                    _stars[i] = star.transform;
                    _starSpeeds[i] = depthRatio * 0.12f; // Local descent speed within backdrop
                }
            }

            // Create visible Neon Base Defense Line at the bottom breach line (Y = -3.85f)
            if (GameObject.Find("BaseDefenseLine") == null)
            {
                var baseLine = new GameObject("BaseDefenseLine");
                baseLine.transform.position = new Vector3(0f, -3.85f, 0f);
                baseLine.transform.localScale = new Vector3(20f, 0.04f, 1f);

                var sr = baseLine.AddComponent<SpriteRenderer>();
                var tex = Texture2D.whiteTexture;
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                sr.color = new Color(0f, 0.85f, 1f, 0.65f); // Glowing cyan energy barrier
                sr.sortingOrder = 20;

                // Subtle red danger glow beneath the line
                var glow = new GameObject("DangerGlow");
                glow.transform.SetParent(baseLine.transform, false);
                glow.transform.localPosition = new Vector3(0f, -0.6f, 0f);
                glow.transform.localScale = new Vector3(1f, 1.2f, 1f);
                var glowSr = glow.AddComponent<SpriteRenderer>();
                glowSr.sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                glowSr.color = new Color(1f, 0.2f, 0.3f, 0.25f);
                glowSr.sortingOrder = 19;
            }
        }

        private void OnEnable()
        {
            EnemyShip.OnReachedBase += HandleReachedBase;
            EnemyShip.OnShipDestroyed += HandleShipDestroyed;
            EscortPod.OnAllyDestroyed += HandleAllyDestroyed;
        }

        private void OnDisable()
        {
            EnemyShip.OnReachedBase -= HandleReachedBase;
            EnemyShip.OnShipDestroyed -= HandleShipDestroyed;
            EscortPod.OnAllyDestroyed -= HandleAllyDestroyed;

            if (targetCamera != null && _isShaking)
            {
                targetCamera.transform.position = _originalCamPos;
            }
        }

        private void Update()
        {
            // 1. Smooth Parallax Starfield Scrolling
            if (_stars != null)
            {
                float dt = Time.deltaTime;
                for (int i = 0; i < _stars.Length; i++)
                {
                    if (_stars[i] == null) continue;

                    Vector3 pos = _stars[i].localPosition;
                    pos.y -= _starSpeeds[i] * dt;

                    // Wrap star around when it scrolls past the bottom
                    if (pos.y < -0.49f)
                    {
                        pos.y = 0.49f;
                        pos.x = Random.Range(-0.48f, 0.48f);
                    }
                    _stars[i].localPosition = pos;
                }
            }

            // 2. Camera Screen Shake
            if (!_isShaking || targetCamera == null)
                return;

            _shakeTimer += Time.deltaTime;

            if (ScreenShakeLogic.IsShakeActive(_shakeTimer, _shakeDuration))
            {
                // Smooth exponential damping
                float damping = 1f - Mathf.Clamp01(_shakeTimer / _shakeDuration);
                float unitX = Random.Range(-1f, 1f);
                float unitY = Random.Range(-1f, 1f);
                Vector3 offset = ScreenShakeLogic.CalculateOffset(_shakeMagnitude * damping, unitX, unitY);
                targetCamera.transform.position = _originalCamPos + offset;
            }
            else
            {
                _isShaking = false;
                targetCamera.transform.position = _originalCamPos;
            }
        }

        private void HandleReachedBase(int damage)
        {
            float mag = ScreenShakeLogic.CalculateShakeMagnitude(damage);
            TriggerShake(ScreenShakeLogic.BaseShakeDuration, mag);
        }

        private void HandleShipDestroyed(int points)
        {
            // Subtle tactile screen shake on destruction
            TriggerShake(0.12f, 0.12f);
        }

        private void HandleAllyDestroyed()
        {
            TriggerShake(ScreenShakeLogic.FriendlyFireDuration, ScreenShakeLogic.FriendlyFireMagnitude);
        }

        public void SetScreenShakeEnabled(bool enabled)
        {
            ScreenShakeEnabled = enabled;
            PlayerPrefs.SetInt(ScreenShakeKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (!enabled && _isShaking && targetCamera != null)
            {
                _isShaking = false;
                targetCamera.transform.position = _originalCamPos;
            }
        }

        public void TriggerShake(float duration, float magnitude)
        {
            if (!ScreenShakeEnabled || duration <= 0f || magnitude <= 0f)
                return;

            _shakeDuration = duration;
            _shakeMagnitude = magnitude;
            _shakeTimer = 0f;
            _isShaking = true;
        }

        /// <summary>
        /// Spawns 8 lightweight expanding debris particles at target position on kill.
        /// Particles decelerate, fade out, and self-clean in 0.3s.
        /// </summary>
        public void SpawnDebrisBurst(Vector3 worldPos, Color color)
        {
            var debrisRoot = new GameObject("DebrisBurst");
            debrisRoot.transform.position = worldPos;

            var tex = Texture2D.whiteTexture;
            var sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));

            for (int i = 0; i < 8; i++)
            {
                var piece = new GameObject($"Shard_{i}");
                piece.transform.SetParent(debrisRoot.transform, false);

                var sr = piece.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = color;
                sr.sortingOrder = 40;
                piece.transform.localScale = new Vector3(0.12f, 0.12f, 1f);

                float angle = i * (360f / 8f) + Random.Range(-15f, 15f);
                float rad = angle * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                float spd = Random.Range(3f, 6f);

                var debrisComp = piece.AddComponent<DebrisShard>();
                debrisComp.Initialize(dir * spd);
            }

            Destroy(debrisRoot, 0.35f);
        }
    }

    /// <summary>
    /// Helper component for individual debris shard movement and fade.
    /// </summary>
    public class DebrisShard : MonoBehaviour
    {
        private Vector2 _velocity;
        private SpriteRenderer _sr;
        private float _lifetime = 0.3f;
        private float _timer;

        public void Initialize(Vector2 velocity)
        {
            _velocity = velocity;
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            transform.position += (Vector3)(_velocity * Time.deltaTime);
            _velocity = Vector2.Lerp(_velocity, Vector2.zero, Time.deltaTime * 8f);

            if (_sr != null)
            {
                Color c = _sr.color;
                c.a = Mathf.Clamp01(1f - (_timer / _lifetime));
                _sr.color = c;
            }
        }
    }
}
