using UnityEngine;

namespace TypeStrike.Data
{
    /// <summary>
    /// ScriptableObject defining static configuration data for an enemy type.
    /// Avoids magic numbers in code per AGENTS.md.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyData", menuName = "TypeStrike/EnemyData")]
    public class EnemyData : ScriptableObject
    {
        [SerializeField] private string enemyName;
        [SerializeField] private GameObject prefab;
        [SerializeField] private int baseDamage = 1;
        [SerializeField] private int scoreValue = 50;
        [SerializeField] private float moveSpeed = 1.0f;
        [SerializeField] private int minWordLength = 3;
        [SerializeField] private int maxWordLength = 4;

        public string EnemyName => enemyName;
        public GameObject Prefab => prefab;
        public int BaseDamage => baseDamage;
        public int ScoreValue => scoreValue;
        public float MoveSpeed => moveSpeed;
        public int MinWordLength => minWordLength;
        public int MaxWordLength => maxWordLength;
    }
}
