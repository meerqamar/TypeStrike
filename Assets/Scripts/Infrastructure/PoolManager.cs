using UnityEngine;
using UnityEngine.Pool;
using TypeStrike.Player;

namespace TypeStrike.Infrastructure
{
    /// <summary>
    /// Centralized object pooling infrastructure using Unity's modern UnityEngine.Pool.ObjectPool.
    /// Manages reusable projectiles and effect objects to eliminate runtime memory allocations (GC zero).
    /// </summary>
    public class PoolManager : MonoBehaviour
    {
        public static PoolManager Instance { get; private set; }

        [Header("Bolt Pooling")]
        [SerializeField] private Bolt boltPrefab;
        [SerializeField] private int defaultBoltCapacity = 20;
        [SerializeField] private int maxBoltPoolSize = 60;

        private ObjectPool<Bolt> _boltPool;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitializePools();
        }

        private void InitializePools()
        {
            _boltPool = new ObjectPool<Bolt>(
                createFunc: CreateBolt,
                actionOnGet: OnGetBolt,
                actionOnRelease: OnReleaseBolt,
                actionOnDestroy: OnDestroyBolt,
                collectionCheck: false,
                defaultCapacity: defaultBoltCapacity,
                maxSize: maxBoltPoolSize
            );
        }

        private Bolt CreateBolt()
        {
            if (boltPrefab != null)
            {
                Bolt instance = Instantiate(boltPrefab, transform);
                instance.gameObject.SetActive(false);
                return instance;
            }

            // Fallback runtime primitive if prefab not assigned
            GameObject fallback = new GameObject("RuntimePooledBolt");
            fallback.transform.SetParent(transform);
            Bolt bolt = fallback.AddComponent<Bolt>();
            fallback.SetActive(false);
            return bolt;
        }

        private void OnGetBolt(Bolt bolt)
        {
            bolt.gameObject.SetActive(true);
        }

        private void OnReleaseBolt(Bolt bolt)
        {
            bolt.gameObject.SetActive(false);
        }

        private void OnDestroyBolt(Bolt bolt)
        {
            Destroy(bolt.gameObject);
        }

        /// <summary>
        /// Retrieves an active Bolt instance from the pool.
        /// </summary>
        public Bolt GetBolt()
        {
            return _boltPool != null ? _boltPool.Get() : null;
        }

        /// <summary>
        /// Releases a Bolt back to the pool.
        /// </summary>
        public void ReleaseBolt(Bolt bolt)
        {
            if (_boltPool != null && bolt != null)
            {
                _boltPool.Release(bolt);
            }
            else if (bolt != null)
            {
                bolt.gameObject.SetActive(false);
            }
        }
    }
}
