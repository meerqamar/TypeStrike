using System.Collections.Generic;
using UnityEngine;
using TypeStrike.Data;
using TypeStrike.Enemies;

namespace TypeStrike.Waves
{
    /// <summary>
    /// Factory for creating and configuring enemy ships.
    /// Selects words from WordBank ensuring that no two ships on screen share the same first letter,
    /// enforcing the lock-on collision prevention rule from AGENTS.md.
    /// </summary>
    public class EnemyFactory : MonoBehaviour
    {
        [Header("Word Source")]
        [SerializeField] private WordBank wordBank;

        public WordBank WordBank => wordBank;

        /// <summary>
        /// Pure static helper that extracts lowercase first letters of all active living ships.
        /// Ideal for EditMode unit testing without a scene.
        /// </summary>
        public static List<char> GetActiveFirstLetters(IEnumerable<EnemyShip> ships)
        {
            var letters = new List<char>();
            if (ships == null)
                return letters;

            foreach (var ship in ships)
            {
                if (ship != null && ship.IsAlive && !string.IsNullOrEmpty(ship.Word))
                {
                    char first = EnemyShip.DeriveFirstLetter(ship.Word);
                    if (first != '\0' && !letters.Contains(first))
                    {
                        letters.Add(first);
                    }
                }
            }

            return letters;
        }

        /// <summary>
        /// Spawns an enemy ship from EnemyData at the specified position with a valid word from WordBank.
        /// </summary>
        public EnemyShip SpawnEnemy(EnemyData data, Vector2 spawnPosition)
        {
            if (data == null || data.Prefab == null)
            {
                Debug.LogWarning("[EnemyFactory] Cannot spawn enemy: EnemyData or Prefab is missing.");
                return null;
            }

            // Exclude first letters of all currently alive ships on screen
            var excludedLetters = GetActiveFirstLetters(EnemyShip.ActiveShips);

            // Fetch a suitable word respecting length and first-letter collision rule
            string word = string.Empty;
            if (wordBank != null)
            {
                word = wordBank.GetWord(data.MinWordLength, data.MaxWordLength, excludedLetters);
            }

            // Fallback word if wordBank could not find a match
            if (string.IsNullOrEmpty(word))
            {
                word = "target";
            }

            GameObject instance = Instantiate(data.Prefab, spawnPosition, Quaternion.identity);
            EnemyShip ship = instance.GetComponent<EnemyShip>();

            if (ship != null)
            {
                ship.SetWord(word);
                ship.SetSpeed(data.MoveSpeed);
            }

            return ship;
        }
    }
}
