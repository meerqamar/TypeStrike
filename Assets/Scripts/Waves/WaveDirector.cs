using System;
using UnityEngine;
using TypeStrike.Core;
using TypeStrike.Data;
using TypeStrike.Enemies;
using TypeStrike.Logic;

namespace TypeStrike.Waves
{
    /// <summary>
    /// Coordinates wave progression and enemy spawn schedules.
    /// Enforces the 12-ship screen limit using Boolean Rule 2 (RuleEvaluator.SpawnAllowed).
    /// Raises OnWaveStarted and OnWaveCleared events, notifying GameManager when a wave concludes.
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        public const int MaxShipsOnScreen = 12;

        public static WaveDirector Instance { get; private set; }

        [Header("Waves & Configuration")]
        [SerializeField] private WaveData[] waves;
        [SerializeField] private EnemyFactory enemyFactory;

        [Header("Spawn Position Range")]
        [SerializeField] private float minSpawnX = -2.2f;
        [SerializeField] private float maxSpawnX = 2.2f;
        [SerializeField] private float spawnY = 5.5f;

        [Header("Level / Wave Scaling")]
        [Tooltip("Speed multiplier added per wave index (e.g., 0.15 = +15% faster each wave).")]
        [SerializeField] private float speedIncreasePerWave = 0.15f;

        [Tooltip("Maximum speed multiplier cap so higher waves stay playable.")]
        [SerializeField] private float maxSpeedMultiplier = 2.5f;

        [Tooltip("Spawn delay multiplier per wave index (e.g., -0.08 = 8% shorter delay each wave).")]
        [SerializeField] private float spawnDelayChangePerWave = -0.08f;

        [Tooltip("Minimum delay in seconds between spawns even at high waves.")]
        [SerializeField] private float minSpawnDelay = 0.15f;

        [Tooltip("Extra horizontal jitter added as wave index increases.")]
        [SerializeField] private float extraJitterPerWave = 0.08f;

        [Tooltip("Maximum horizontal jitter allowed.")]
        [SerializeField] private float maxJitter = 0.75f;

        // Events per AGENTS.md
        public static event Action<int> OnWaveStarted;
        public static event Action OnWaveCleared;

        private int _currentWaveIndex;
        private int _currentSpawnIndex;
        private float _spawnTimer;
        private bool _isWaveActive;

        public int CurrentWaveIndex => _currentWaveIndex;
        public int CurrentSpawnIndex => _currentSpawnIndex;
        public bool IsWaveActive => _isWaveActive;
        public WaveData CurrentWave => (waves != null && _currentWaveIndex < waves.Length) ? waves[_currentWaveIndex] : null;

        public float CurrentSpeedMultiplier =>
            Mathf.Min(maxSpeedMultiplier, 1f + Mathf.Max(0, _currentWaveIndex) * speedIncreasePerWave);

        public float CurrentSpawnDelayMultiplier =>
            Mathf.Max(0.25f, 1f + Mathf.Max(0, _currentWaveIndex) * spawnDelayChangePerWave);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            // Start Wave 1 on game start
            StartWave(0);
        }

        /// <summary>
        /// Pure helper evaluating Rule 2: SpawnAllowed(screenFull, bossActive).
        /// Ideal for unit testing without scene objects.
        /// </summary>
        public static bool CheckSpawnAllowed(int activeShipCount, bool bossActive = false)
        {
            bool screenFull = activeShipCount >= MaxShipsOnScreen;
            return RuleEvaluator.SpawnAllowed(screenFull, bossActive);
        }

        /// <summary>
        /// Pure helper determining whether all wave enemies have spawned and been defeated.
        /// </summary>
        public static bool CheckWaveCleared(int spawnedCount, int totalWaveEnemies, int activeLivingShips)
        {
            return spawnedCount >= totalWaveEnemies && activeLivingShips <= 0;
        }

        public void StartWave(int waveIndex)
        {
            if (waves == null || waveIndex < 0 || waveIndex >= waves.Length)
                return;

            _currentWaveIndex = waveIndex;
            _currentSpawnIndex = 0;
            _spawnTimer = 0f;
            _isWaveActive = true;

            int waveNumber = waves[_currentWaveIndex] != null ? waves[_currentWaveIndex].WaveNumber : (_currentWaveIndex + 1);
            OnWaveStarted?.Invoke(waveNumber);
            Debug.Log($"[WaveDirector] Wave {waveNumber} Started! Speed Mult: {CurrentSpeedMultiplier:F2}x");
        }

        private void Update()
        {
            if (!_isWaveActive || CurrentWave == null)
                return;

            // Only spawn during active Playing state
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameFlowState.Playing)
                return;

            // Phase 1: Spawning queue
            if (_currentSpawnIndex < CurrentWave.TotalEnemies)
            {
                // Enforce Rule 2: Screen limit check (F = activeShips >= 12, B = bossActive)
                bool canSpawn = CheckSpawnAllowed(EnemyShip.ActiveShips.Count, bossActive: false);

                if (canSpawn)
                {
                    _spawnTimer += Time.deltaTime;
                    var entry = CurrentWave.Spawns[_currentSpawnIndex];
                    float scaledDelay = Mathf.Max(minSpawnDelay, entry.delayAfterPrevious * CurrentSpawnDelayMultiplier);

                    if (_spawnTimer >= scaledDelay)
                    {
                        _spawnTimer = 0f;
                        SpawnNextEnemy(entry);
                        _currentSpawnIndex++;
                    }
                }
            }
            // Phase 2: Completion check
            else
            {
                if (CheckWaveCleared(_currentSpawnIndex, CurrentWave.TotalEnemies, EnemyShip.ActiveShips.Count))
                {
                    HandleWaveCleared();
                }
            }
        }

        private void SpawnNextEnemy(SpawnEntry entry)
        {
            if (enemyFactory == null || entry.enemyData == null)
                return;

            // Distribute across 3 distinct flight lanes (Left, Center, Right) with wave-scaled jitter
            float[] lanes = new float[] { -1.5f, 0f, 1.5f };
            float baseLane = lanes[_currentSpawnIndex % lanes.Length];
            float jitterRange = Mathf.Min(maxJitter, 0.35f + Mathf.Max(0, _currentWaveIndex) * extraJitterPerWave);
            float jitter = UnityEngine.Random.Range(-jitterRange, jitterRange);
            float spawnX = Mathf.Clamp(baseLane + jitter, minSpawnX, maxSpawnX);

            Vector2 spawnPos = new Vector2(spawnX, spawnY);
            EnemyShip spawnedShip = enemyFactory.SpawnEnemy(entry.enemyData, spawnPos);

            if (spawnedShip != null)
            {
                spawnedShip.SetSpeed(spawnedShip.Speed * CurrentSpeedMultiplier);
            }
        }

        private void HandleWaveCleared()
        {
            _isWaveActive = false;
            OnWaveCleared?.Invoke();
            Debug.Log($"[WaveDirector] Wave {CurrentWave.WaveNumber} Cleared!");

            bool wavesRemain = (_currentWaveIndex + 1) < waves.Length;

            if (GameManager.Instance != null)
            {
                if (wavesRemain)
                {
                    GameManager.Instance.OnWaveCleared(true);
                }
                else
                {
                    // All waves completed: Victory!
                    GameManager.Instance.HandleGameWon();
                }
            }

            if (wavesRemain)
            {
                _currentWaveIndex++;
            }
        }
    }
}