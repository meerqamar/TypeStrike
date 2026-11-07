using System;
using System.Collections.Generic;
using UnityEngine;

namespace TypeStrike.Data
{
    /// <summary>
    /// Configuration entry for a single enemy spawn event within a wave.
    /// </summary>
    [Serializable]
    public struct SpawnEntry
    {
        [Tooltip("The type of enemy to spawn.")]
        public EnemyData enemyData;

        [Tooltip("Delay in seconds after the previous spawn before this enemy appears.")]
        public float delayAfterPrevious;
    }

    /// <summary>
    /// ScriptableObject defining wave composition and spawn schedule.
    /// Used by WaveDirector to orchestrate enemy encounters without hardcoded values.
    /// </summary>
    [CreateAssetMenu(fileName = "WaveData", menuName = "TypeStrike/WaveData")]
    public class WaveData : ScriptableObject
    {
        [SerializeField] private int waveNumber = 1;
        [SerializeField] private SpawnEntry[] spawns;

        public int WaveNumber => waveNumber;
        public IReadOnlyList<SpawnEntry> Spawns => spawns;
        public int TotalEnemies => spawns != null ? spawns.Length : 0;
    }
}
