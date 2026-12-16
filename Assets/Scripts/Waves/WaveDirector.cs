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
        [SerializeField] private float minSpawnX = -5.8f;
        [SerializeField] private float maxSpawnX = 5.8f;
        [SerializeField] private float spawnY = 5.1f;

        [Header("Level / Wave Scaling")]
        [Tooltip("Base speed multiplier on Wave 1 (very calm, realistic warm-up).")]
        [SerializeField] private float baseWaveSpeedMultiplier = 0.38f;

        [Tooltip("Speed multiplier added per wave index (smooth progressive ramp each wave).")]
        [SerializeField] private float speedIncreasePerWave = 0.13f;

        [Tooltip("Maximum speed multiplier cap so higher waves stay playable.")]
        [SerializeField] private float maxSpeedMultiplier = 1.15f;

        [Tooltip("Base seconds between enemy spawns on Wave 1.")]
        [SerializeField] private float baseSpawnInterval = 2.60f;

        [Tooltip("How many seconds faster enemies spawn each wave.")]
        [SerializeField] private float spawnIntervalStepPerWave = 0.28f;

        [Tooltip("Minimum delay in seconds between spawns even at high waves.")]
        [SerializeField] private float minSpawnDelay = 1.10f;

        [Tooltip("Quick stagger delay (seconds) between ships in a wave's opening multi-ship salvo.")]
        [SerializeField] private float salvoStaggerDelay = 0.55f;

        [Tooltip("Extra horizontal jitter added as wave index increases.")]
        [SerializeField] private float extraJitterPerWave = 0.05f;

        [Tooltip("Maximum horizontal jitter allowed.")]
        [SerializeField] private float maxJitter = 0.45f;

        // Events per AGENTS.md
        public static event Action<int> OnWaveStarted;
        public static event Action OnWaveCleared;

        private int _currentWaveIndex;
        private int _currentSpawnIndex;
        private int _currentWaveTargetCount;
        private int _openingSalvoCount;
        private float _spawnTimer;
        private bool _isWaveActive;
        private OvermindBoss _activeBoss;

        public int CurrentWaveIndex => _currentWaveIndex;
        public int CurrentSpawnIndex => _currentSpawnIndex;
        public bool IsWaveActive => _isWaveActive;
        public bool IsBossActive => _activeBoss != null && _activeBoss.IsAlive;
        public WaveData CurrentWave => (waves != null && _currentWaveIndex < waves.Length) ? waves[_currentWaveIndex] : null;

        public float CurrentSpeedMultiplier =>
            Mathf.Min(maxSpeedMultiplier, baseWaveSpeedMultiplier + Mathf.Max(0, _currentWaveIndex) * speedIncreasePerWave);

        public float CurrentSpawnInterval =>
            Mathf.Max(minSpawnDelay, baseSpawnInterval - Mathf.Max(0, _currentWaveIndex) * spawnIntervalStepPerWave);

        /// <summary>
        /// Progressive per-wave on-screen ship cap so early waves stay clean & calm while later waves ramp up.
        /// Always bounded by Rule 2 (MaxShipsOnScreen = 12).
        /// </summary>
        public int CurrentWaveMaxConcurrentShips =>
            Mathf.Min(MaxShipsOnScreen, 3 + Mathf.Max(0, _currentWaveIndex));

        private int GetTargetEnemyCountForWave(WaveData wave, int waveIndex)
        {
            int assetCount = wave != null ? wave.TotalEnemies : 0;
            if (assetCount <= 0) return 0;
            // Arcade typing progression: Wave 1 = 6 ships, Wave 2 = 8, ..., Wave 6 = 16
            int desiredCount = 6 + Mathf.Max(0, waveIndex) * 2;
            return Mathf.Max(assetCount, desiredCount);
        }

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
            _activeBoss = null;
            _spawnTimer = 0f;
            _isWaveActive = true;

            int waveNumber = waves[_currentWaveIndex] != null ? waves[_currentWaveIndex].WaveNumber : (_currentWaveIndex + 1);

            // Wave 6 (Final Wave): Overmind Boss confrontation per Proposal Sec 1.10 & CRC Card #14!
            if (waveNumber >= 6)
            {
                _currentWaveTargetCount = 0; // Rule 2 pauses regular spawning while Boss is active
                OnWaveStarted?.Invoke(waveNumber);
                SpawnOvermindBoss();
                Debug.Log($"[WaveDirector] Wave {waveNumber} Started: OVERMIND BOSS ENCOUNTER!");
                return;
            }

            _currentWaveTargetCount = GetTargetEnemyCountForWave(waves[_currentWaveIndex], waveIndex);
            // Opening multi-ship salvo: 2 ships immediately on Waves 1-2, 3 ships on Waves 3+
            _openingSalvoCount = waveIndex >= 2 ? 3 : 2;

            OnWaveStarted?.Invoke(waveNumber);
            Debug.Log($"[WaveDirector] Wave {waveNumber} Started! Ships: {_currentWaveTargetCount}, Speed: {CurrentSpeedMultiplier:F2}x, Interval: {CurrentSpawnInterval:F2}s");
        }

        private void SpawnOvermindBoss()
        {
            var bossGO = new GameObject("OvermindBoss");
            bossGO.transform.position = new Vector3(0f, 3.2f, 0f);
            _activeBoss = bossGO.AddComponent<OvermindBoss>();

            // Reuse Cruiser/Tank sprite for the commanding flagship hull
            Sprite bossSprite = null;
            if (waves != null && waves.Length > 0)
            {
                foreach (var w in waves)
                {
                    if (w == null || w.Spawns == null) continue;
                    foreach (var s in w.Spawns)
                    {
                        if (s.enemyData != null && s.enemyData.Prefab != null &&
                            (s.enemyData.Prefab.GetComponent<ShieldedCruiser>() != null || s.enemyData.Prefab.GetComponent<Tank>() != null))
                        {
                            var sr = s.enemyData.Prefab.GetComponentInChildren<SpriteRenderer>();
                            if (sr != null) { bossSprite = sr.sprite; break; }
                        }
                    }
                    if (bossSprite != null) break;
                }
            }

            WordBank bank = enemyFactory != null ? enemyFactory.WordBank : null;
            _activeBoss.ConfigureRuntimeBoss(bank, bossSprite, SpawnBossPhaseScouts);
            UI.RelayAI.Instance?.Broadcast("WARNING: OVERMIND FLAGSHIP DETECTED! Break its shields to win!");
        }

        private void SpawnBossPhaseScouts()
        {
            if (enemyFactory == null || waves == null || waves.Length == 0 || waves[0] == null || waves[0].TotalEnemies == 0)
                return;

            // Spawn 3 between-phase Scouts directly outside Rule 2 limit per CRC Card #14 & Sec 4.4
            var scoutEntry = waves[0].Spawns[0];
            float[] positions = new float[] { -3.8f, 0f, 3.8f };
            for (int i = 0; i < positions.Length; i++)
            {
                var ship = enemyFactory.SpawnEnemy(scoutEntry.enemyData, new Vector2(positions[i], spawnY));
                if (ship != null)
                {
                    ship.SetSpeed(0.75f);
                }
            }
        }

        private void Update()
        {
            if (!_isWaveActive || CurrentWave == null)
                return;

            // Only spawn during active Playing state
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameFlowState.Playing)
                return;

            // During Boss wave, OvermindBoss handles defeat -> Victory directly; Rule 2 blocks normal spawns while Boss is active
            if (IsBossActive)
            {
                return;
            }

            if (CurrentWave.TotalEnemies <= 0)
                return;

            // Phase 1: Spawning queue
            if (_currentSpawnIndex < _currentWaveTargetCount)
            {
                // Enforce Rule 2 (SpawnAllowed = !F && !B) + progressive per-wave on-screen cap
                bool canSpawn = CheckSpawnAllowed(EnemyShip.ActiveShips.Count, bossActive: IsBossActive)
                    && EnemyShip.ActiveShips.Count < CurrentWaveMaxConcurrentShips;

                if (canSpawn)
                {
                    _spawnTimer += Time.deltaTime;
                    float requiredDelay = GetNextSpawnDelay();

                    if (_spawnTimer >= requiredDelay)
                    {
                        _spawnTimer = 0f;
                        var entry = CurrentWave.Spawns[_currentSpawnIndex % CurrentWave.TotalEnemies];
                        SpawnNextEnemy(entry);
                        _currentSpawnIndex++;
                    }
                }
            }
            // Phase 2: Completion check
            else
            {
                if (CheckWaveCleared(_currentSpawnIndex, _currentWaveTargetCount, EnemyShip.ActiveShips.Count))
                {
                    HandleWaveCleared();
                }
            }
        }

        private float GetNextSpawnDelay()
        {
            // First ship of the wave appears almost immediately
            if (_currentSpawnIndex == 0)
                return 0.15f;

            // Opening salvo: bring in 2-3 ships together across distinct lanes
            if (_currentSpawnIndex < _openingSalvoCount)
                return salvoStaggerDelay;

            // Anti-dead-air rule: if player cleared all hostile ships on screen, send next ship immediately!
            if (CountActiveHostiles() == 0)
                return 0.25f;

            return CurrentSpawnInterval;
        }

        private static int CountActiveHostiles()
        {
            int count = 0;
            var ships = EnemyShip.ActiveShips;
            if (ships == null) return 0;
            for (int i = 0; i < ships.Count; i++)
            {
                if (ships[i] != null && ships[i].IsAlive && !(ships[i] is EscortPod))
                {
                    count++;
                }
            }
            return count;
        }

        private void SpawnNextEnemy(SpawnEntry entry)
        {
            if (enemyFactory == null || entry.enemyData == null)
                return;

            // Compute safe horizontal playfield width dynamically from Camera so ships spread cleanly across the screen
            float safeMinX = minSpawnX;
            float safeMaxX = maxSpawnX;
            if (Camera.main != null && Camera.main.orthographic)
            {
                float camHalfWidth = Camera.main.orthographicSize * Camera.main.aspect;
                float camBound = Mathf.Max(2.4f, camHalfWidth - 1.4f);
                safeMinX = Mathf.Max(safeMinX, -camBound);
                safeMaxX = Mathf.Min(safeMaxX, camBound);
            }

            // Spread cleanly across 5 wide, non-overlapping flight lanes (shuffled pattern so adjacent spawns stay far apart)
            float[] normalizedLanes = new float[] { -0.88f, 0.44f, -0.44f, 0.88f, 0.0f };
            float halfSpan = (safeMaxX - safeMinX) * 0.5f;
            float centerX = (safeMaxX + safeMinX) * 0.5f;
            float baseLane = centerX + normalizedLanes[_currentSpawnIndex % normalizedLanes.Length] * halfSpan;
            float jitterRange = Mathf.Min(maxJitter, 0.20f + Mathf.Max(0, _currentWaveIndex) * extraJitterPerWave);
            float jitter = UnityEngine.Random.Range(-jitterRange, jitterRange);
            float spawnX = Mathf.Clamp(baseLane + jitter, safeMinX, safeMaxX);

            Vector2 spawnPos = new Vector2(spawnX, spawnY);
            EnemyShip spawnedShip = enemyFactory.SpawnEnemy(entry.enemyData, spawnPos);

            if (spawnedShip != null)
            {
                // Smooth, realistic speed per wave: Wave 1 starts very calm (~0.38 u/s) and ramps up cleanly each wave.
                // Shielded Cruisers and Heavy Tanks (BaseDamage >= 2) move slightly slower for fair readability.
                float typeFactor = spawnedShip is ShieldedCruiser ? 0.85f
                    : (spawnedShip.BaseDamage >= 2 ? 0.82f : 1.0f);
                spawnedShip.SetSpeed(typeFactor * CurrentSpeedMultiplier);

                // Notify RelayAI for first-appearance tips (Proposal Sec 2.8 & CRC Card #23)
                if (spawnedShip is ShieldedCruiser)
                {
                    UI.RelayAI.Instance?.NotifyCruiserSpawned();
                }
                else if (spawnedShip is EscortPod)
                {
                    UI.RelayAI.Instance?.NotifyEscortPodSpawned();
                }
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