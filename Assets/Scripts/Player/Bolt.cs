using System;
using UnityEngine;
using TypeStrike.Infrastructure;
using TypeStrike.Effects;

namespace TypeStrike.Player
{
    /// <summary>
    /// Player laser projectile pooled via UnityEngine.Pool.ObjectPool.
    /// Fires from PlayerShip toward the locked target when a correct letter is typed.
    /// Features a bold glowing cyan laser bolt, smooth flight, and impact spark feedback on hit.
    /// Recycles back to PoolManager upon reaching target position with zero per-frame allocations.
    /// </summary>
    public class Bolt : MonoBehaviour
    {
        [Header("Projectile Settings")]
        [SerializeField] private float speed = 22f; // Optimal speed: fast yet clearly visible streak

        private Vector2 _targetPosition;
        private bool _isFlying;
        private Action<Bolt> _onImpact;

        public float Speed => speed;

        private void Awake()
        {
            EnsureBoltVisual();
        }

        private void EnsureBoltVisual()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = gameObject.AddComponent<SpriteRenderer>();
            }

            if (sr.sprite == null)
            {
                var tex = Texture2D.whiteTexture;
                sr.sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            }

            sr.color = new Color(0f, 1f, 1f, 1f); // Intense Neon Cyan Laser
            sr.sortingOrder = 50;                 // Renders prominently above ships and backdrops
            transform.localScale = new Vector3(0.35f, 1.1f, 1f); // Chunky, unmissable laser bolt
        }

        /// <summary>
        /// Launches the bolt from startPosition towards targetPosition.
        /// </summary>
        public void Launch(Vector2 startPosition, Vector2 targetPosition, Action<Bolt> onImpact = null)
        {
            EnsureBoltVisual();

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
            if (Vector2.Distance(transform.position, _targetPosition) <= 0.25f)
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
