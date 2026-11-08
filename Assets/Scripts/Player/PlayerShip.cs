using UnityEngine;
using TypeStrike.Input;

namespace TypeStrike.Player
{
    /// <summary>
    /// Player ship controller fixed at the bottom centre of the screen.
    /// Smoothly rotates to track the currently locked enemy ship, renders a tactical neon lock-on tracer line,
    /// fires glowing laser bolts with tactile muzzle recoil, and returns to upright orientation when unlocked.
    /// </summary>
    public class PlayerShip : MonoBehaviour
    {
        [Header("Targeting & Input")]
        [SerializeField] private TypingInput typingInput;
        [SerializeField] private Transform firePoint;

        [Header("Rotation Settings")]
        [SerializeField] private float rotationSpeed = 720f; // Degrees per second
        [SerializeField] private float defaultAngle = 0f;

        private Vector3 _basePosition;
        private Vector3 _recoilOffset;
        private LineRenderer _tracerLine;

        public float RotationSpeed => rotationSpeed;
        public float DefaultAngle => defaultAngle;

        private void Awake()
        {
            _basePosition = transform.position;

            if (typingInput == null)
            {
                typingInput = FindAnyObjectByType<TypingInput>();
            }

            SetupTracerLine();
        }

        private void SetupTracerLine()
        {
            _tracerLine = GetComponent<LineRenderer>();
            if (_tracerLine == null)
            {
                _tracerLine = gameObject.AddComponent<LineRenderer>();
            }

            _tracerLine.startWidth = 0.035f;
            _tracerLine.endWidth = 0.035f;
            _tracerLine.positionCount = 2;
            _tracerLine.useWorldSpace = true;

            // Faint neon cyan targeting tracer
            Color startColor = new Color(0f, 1f, 1f, 0.45f);
            Color endColor = new Color(0f, 1f, 1f, 0.15f);
            _tracerLine.startColor = startColor;
            _tracerLine.endColor = endColor;

            // Simple unlit material for line
            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                _tracerLine.material = new Material(shader);
            }
            _tracerLine.sortingOrder = 30;
            _tracerLine.enabled = false;
        }

        private void OnEnable()
        {
            TypingInput.OnLetterTyped += HandleLetterTyped;
        }

        private void OnDisable()
        {
            TypingInput.OnLetterTyped -= HandleLetterTyped;
            if (_tracerLine != null)
            {
                _tracerLine.enabled = false;
            }
        }

        private void HandleLetterTyped(char letter, bool correct)
        {
            if (!correct)
                return;

            if (typingInput == null)
            {
                typingInput = FindAnyObjectByType<TypingInput>();
            }

            if (typingInput == null || !typingInput.HasActiveLock || typingInput.LockedShip == null)
                return;

            if (Infrastructure.PoolManager.Instance != null)
            {
                Bolt bolt = Infrastructure.PoolManager.Instance.GetBolt();
                if (bolt != null)
                {
                    // Fire cleanly from the forward tip/nose of the ship
                    Vector2 startPos = firePoint != null 
                        ? (Vector2)firePoint.position 
                        : (Vector2)transform.position + (Vector2)(transform.up * 0.8f);

                    bolt.Launch(startPos, typingInput.LockedShip.transform.position);

                    // Tactile muzzle recoil kickback
                    _recoilOffset -= transform.up * 0.08f;
                }
            }
        }

        private void Update()
        {
            // 1. Smooth Ship Rotation to Track Locked Enemy
            Quaternion targetRotation = GetTargetRotation();
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );

            // 2. Muzzle Recoil Recovery Spring
            _recoilOffset = Vector3.Lerp(_recoilOffset, Vector3.zero, Time.deltaTime * 15f);
            transform.position = _basePosition + _recoilOffset;

            // 3. Update Tactical Lock-On Tracer Line
            UpdateLockOnTracer();
        }

        private void UpdateLockOnTracer()
        {
            if (_tracerLine == null) return;

            if (typingInput != null && typingInput.HasActiveLock && typingInput.LockedShip != null)
            {
                _tracerLine.enabled = true;
                Vector3 muzzlePos = firePoint != null ? firePoint.position : transform.position + transform.up * 0.8f;
                Vector3 targetPos = typingInput.LockedShip.transform.position;

                _tracerLine.SetPosition(0, muzzlePos);
                _tracerLine.SetPosition(1, targetPos);
            }
            else
            {
                _tracerLine.enabled = false;
            }
        }

        private Quaternion GetTargetRotation()
        {
            if (typingInput != null && typingInput.HasActiveLock && typingInput.LockedShip != null)
            {
                Vector2 targetPos = typingInput.LockedShip.transform.position;
                float angle = CalculateAngleToTarget(transform.position, targetPos);
                return Quaternion.Euler(0f, 0f, angle);
            }

            return Quaternion.Euler(0f, 0f, defaultAngle);
        }

        /// <summary>
        /// Pure static helper that calculates the 2D rotation angle (in degrees) to face a target,
        /// assuming the sprite's forward/nose points along Vector2.up (0 degrees).
        /// Ideal for unit testing without scene objects.
        /// </summary>
        public static float CalculateAngleToTarget(Vector2 from, Vector2 to)
        {
            Vector2 direction = to - from;
            if (direction.sqrMagnitude < 0.0001f)
                return 0f;

            // In 2D, sprite facing up (0, 1) corresponds to 0 degrees rotation.
            // Atan2(y, x) measures angle from (1, 0), so subtracting 90 aligns 0 deg with Vector2.up.
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            return NormalizeAngle(angle);
        }

        /// <summary>
        /// Normalizes an angle into the [-180, 180] degree range.
        /// </summary>
        public static float NormalizeAngle(float angle)
        {
            while (angle > 180f) angle -= 360f;
            while (angle <= -180f) angle += 360f;
            return angle;
        }
    }
}
