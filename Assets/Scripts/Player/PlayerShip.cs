using UnityEngine;
using TypeStrike.Input;

namespace TypeStrike.Player
{
    /// <summary>
    /// Player ship controller fixed at the bottom centre of the screen.
    /// Smoothly rotates to track the currently locked enemy ship, and returns to
    /// an upright orientation when no enemy is locked.
    /// </summary>
    public class PlayerShip : MonoBehaviour
    {
        [Header("Targeting & Input")]
        [SerializeField] private TypingInput typingInput;
        [SerializeField] private Transform firePoint;

        [Header("Rotation Settings")]
        [SerializeField] private float rotationSpeed = 720f; // Degrees per second
        [SerializeField] private float defaultAngle = 0f;

        public float RotationSpeed => rotationSpeed;
        public float DefaultAngle => defaultAngle;

        private void OnEnable()
        {
            TypingInput.OnLetterTyped += HandleLetterTyped;
        }

        private void OnDisable()
        {
            TypingInput.OnLetterTyped -= HandleLetterTyped;
        }

        private void HandleLetterTyped(char letter, bool correct)
        {
            if (!correct || typingInput == null || !typingInput.HasActiveLock || typingInput.LockedShip == null)
                return;

            if (Infrastructure.PoolManager.Instance != null)
            {
                Bolt bolt = Infrastructure.PoolManager.Instance.GetBolt();
                if (bolt != null)
                {
                    Vector2 startPos = firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;
                    bolt.Launch(startPos, typingInput.LockedShip.transform.position);
                }
            }
        }

        private void Update()
        {
            Quaternion targetRotation = GetTargetRotation();
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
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
