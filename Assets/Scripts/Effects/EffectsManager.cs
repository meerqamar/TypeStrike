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
    /// Central manager for visual feedback, screen shake, and hit impacts.
    /// Observes base breaches and friendly fire events per AGENTS.md.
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

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (targetCamera != null)
            {
                _originalCamPos = targetCamera.transform.position;
            }
        }

        private void OnEnable()
        {
            EnemyShip.OnReachedBase += HandleReachedBase;
            EscortPod.OnAllyDestroyed += HandleAllyDestroyed;
        }

        private void OnDisable()
        {
            EnemyShip.OnReachedBase -= HandleReachedBase;
            EscortPod.OnAllyDestroyed -= HandleAllyDestroyed;

            // Restore camera position safely
            if (targetCamera != null && _isShaking)
            {
                targetCamera.transform.position = _originalCamPos;
            }
        }

        private void Update()
        {
            if (!_isShaking || targetCamera == null)
                return;

            _shakeTimer += Time.deltaTime;

            if (ScreenShakeLogic.IsShakeActive(_shakeTimer, _shakeDuration))
            {
                float unitX = Random.Range(-1f, 1f);
                float unitY = Random.Range(-1f, 1f);
                Vector3 offset = ScreenShakeLogic.CalculateOffset(_shakeMagnitude, unitX, unitY);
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

        private void HandleAllyDestroyed()
        {
            TriggerShake(ScreenShakeLogic.FriendlyFireDuration, ScreenShakeLogic.FriendlyFireMagnitude);
        }

        public void TriggerShake(float duration, float magnitude)
        {
            if (duration <= 0f || magnitude <= 0f)
                return;

            _shakeDuration = duration;
            _shakeMagnitude = magnitude;
            _shakeTimer = 0f;
            _isShaking = true;
        }
    }
}
