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
            if (waves == null || waveIndex >= waves.Length)
                return;

            _currentWaveIndex = waveIndex;
            _currentSpawnIndex = 0;
            _spawnTimer = 0f;
            _isWaveActive = true;

            int waveNumber = waves[_currentWaveIndex] != null ? waves[_currentWaveIndex].WaveNumber : (_currentWaveIndex + 1);
            OnWaveStarted?.Invoke(waveNumber);
            Debug.Log($"[WaveDirector] Wave {waveNumber} Started!");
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

                    if (_spawnTimer >= entry.delayAfterPrevious)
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

            // Distribute across 3 distinct flight lanes (Left, Center, Right) with subtle organic jitter
            // Prevents ships and words from overlapping/clumping, creating a clean arcade sequence!
            float[] lanes = new float[] { -1.5f, 0f, 1.5f };
            float baseLane = lanes[_currentSpawnIndex % lanes.Length];
            float jitter = UnityEngine.Random.Range(-0.35f, 0.35f);
            float spawnX = Mathf.Clamp(baseLane + jitter, minSpawnX, maxSpawnX);

            Vector2 spawnPos = new Vector2(spawnX, spawnY);
            enemyFactory.SpawnEnemy(entry.enemyData, spawnPos);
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
