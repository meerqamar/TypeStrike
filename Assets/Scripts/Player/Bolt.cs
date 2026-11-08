using System;
using UnityEngine;
using TypeStrike.Infrastructure;

namespace TypeStrike.Player
{
    /// <summary>
    /// Player laser projectile pooled via UnityEngine.Pool.ObjectPool.
    /// Fires from PlayerShip toward the locked target when a correct letter is typed.
    /// Recycles back to PoolManager upon reaching target position with zero per-frame allocations.
    /// </summary>
    public class Bolt : MonoBehaviour
    {
        [Header("Projectile Settings")]
        [SerializeField] private float speed = 30f;

        private Vector2 _targetPosition;
        private bool _isFlying;
        private Action<Bolt> _onImpact;

        public float Speed => speed;

        /// <summary>
        /// Launches the bolt from startPosition towards targetPosition.
        /// </summary>
        public void Launch(Vector2 startPosition, Vector2 targetPosition, Action<Bolt> onImpact = null)
        {
            transform.position = startPosition;
            _targetPosition = targetPosition;
            _onImpact = onImpact;
            _isFlying = true;

            // Orient the bolt along its flight path using PlayerShip's 2D angle helper
            float angle = PlayerShip.CalculateAngleToTarget(startPosition, targetPosition);
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void OnDisable()
        {
            _isFlying = false;
            _onImpact = null;
        }

        private void Update()
        {
            if (!_isFlying || this == null)
                return;

            transform.position = Vector2.MoveTowards(
                transform.position,
                _targetPosition,
                speed * Time.deltaTime
            );

            // Reached destination
            if (Vector2.Distance(transform.position, _targetPosition) <= 0.15f)
            {
                _isFlying = false;
                _onImpact?.Invoke(this);

                // Recycle back to PoolManager
                if (PoolManager.Instance != null)
                {
                    PoolManager.Instance.ReleaseBolt(this);
                }
                else
                {
                    gameObject.SetActive(false);
                }
            }
        }
    }
}
