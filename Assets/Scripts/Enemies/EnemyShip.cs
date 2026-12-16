using System;
using System.Collections.Generic;
using UnityEngine;
using TypeStrike.UI;

namespace TypeStrike.Enemies
{
    /// <summary>
    /// Abstract base class for all enemy ships descending toward the player base.
    /// Delegates lifecycle transitions to EnemyStateMachine, manages vertical descent,
    /// detects base line breaches, and maintains a zero-allocation static registry.
    /// </summary>
    public abstract class EnemyShip : MonoBehaviour
    {
        /// <summary>
        /// Raised when an enemy reaches the player base line. Parameter: base damage dealt.
        /// IMPORTANT: Subscribers must unsubscribe in OnDisable to prevent memory leaks across scene reloads.
        /// </summary>
        public static event Action<int> OnReachedBase;

        /// <summary>
        /// Raised when an enemy is destroyed by typing. Parameter: score points earned.
        /// IMPORTANT: Subscribers must unsubscribe in OnDisable to prevent memory leaks across scene reloads.
        /// </summary>
        public static event Action<int> OnShipDestroyed;

        private static readonly List<EnemyShip> s_activeShips = new List<EnemyShip>();
        public static IReadOnlyList<EnemyShip> ActiveShips => s_activeShips;

        [Header("Movement & Base")]
        [SerializeField] private float speed = 1.0f;
        [SerializeField] private float baseLineY = -4.0f;
        [SerializeField] private float spawnDelay = 0.05f;

        [Header("Typing & Display")]
        [SerializeField] private string word;
        [SerializeField] private WordDisplay wordDisplay;

        private readonly EnemyStateMachine _stateMachine = new EnemyStateMachine();
        private float _spawnTimer;

        public EnemyState CurrentState => _stateMachine.CurrentState;
        public virtual bool IsAlive => _stateMachine.IsAlive;
        public virtual bool IsOnScreen => true;

        public virtual string Word => word;
        public WordDisplay WordDisplayComponent => wordDisplay;
        public abstract int BaseDamage { get; }
        public abstract int ScoreValue { get; }

        public float Speed => speed;
        public float BaseLineY => baseLineY;
        public float SpawnDelay => spawnDelay;

        /// <summary>
        /// Pure helper to derive the lowercase first character of any word string.
        /// Returns '\0' if word is null or empty.
        /// </summary>
        public static char DeriveFirstLetter(string word) =>
            string.IsNullOrEmpty(word) ? '\0' : char.ToLowerInvariant(word[0]);

        /// <summary>
        /// First letter of Word in lowercase. Returns '\0' if Word is empty.
        /// </summary>
        public char FirstLetter => DeriveFirstLetter(Word);

        protected virtual void OnEnable()
        {
            if (!s_activeShips.Contains(this))
            {
                s_activeShips.Add(this);
            }
        }

        protected virtual void OnDisable()
        {
            s_activeShips.Remove(this);
        }

        protected virtual void OnDestroy()
        {
            s_activeShips.Remove(this);
        }

        protected virtual void Start()
        {
            if (!string.IsNullOrEmpty(word) && wordDisplay != null)
            {
                wordDisplay.SetWord(word);
            }
        }

        protected virtual void Update()
        {
            // Early return if ship is in terminal state (Dying or ReachedBase)
            if (!IsAlive)
                return;

            // Handle spawn delay before descent begins
            if (CurrentState == EnemyState.Spawning)
            {
                _spawnTimer += Time.deltaTime;
                if (_spawnTimer >= spawnDelay)
                {
                    _stateMachine.StartDescent();
                }
                return;
            }

            // Descend when in Descending or Locked state
            if (_stateMachine.CanMove)
            {
                transform.Translate(Vector3.down * (speed * Time.deltaTime));

                // Check base line breach (fires only once while alive)
                if (transform.position.y <= baseLineY)
                {
                    HandleReachedBase();
                }
            }
        }

        protected virtual void HandleReachedBase()
        {
            if (_stateMachine.ReachBase())
            {
                OnReachedBase?.Invoke(BaseDamage);
                Debug.LogWarning($"[Base Breach] Enemy '{Word}' crossed the base line! Dealing {BaseDamage} damage.");
                gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Sets a new target word and updates the associated WordDisplay.
        /// </summary>
        public virtual void SetWord(string newWord)
        {
            word = newWord;
            if (wordDisplay != null && !string.IsNullOrEmpty(newWord))
            {
                wordDisplay.SetWord(newWord);
            }
        }

        /// <summary>
        /// Allows runtime-constructed subclasses (e.g., OvermindBoss) to attach a WordDisplay cleanly.
        /// </summary>
        protected void AttachWordDisplay(WordDisplay display)
        {
            wordDisplay = display;
            if (wordDisplay != null && !string.IsNullOrEmpty(word))
            {
                wordDisplay.SetWord(word);
            }
        }

        /// <summary>
        /// Sets movement descent speed.
        /// </summary>
        public void SetSpeed(float newSpeed)
        {
            if (newSpeed > 0f)
            {
                speed = newSpeed;
            }
        }

        /// <summary>
        /// Called when this ship is locked onto by TypingInput.
        /// </summary>
        public virtual void OnLocked()
        {
            if (_stateMachine.Lock())
            {
                wordDisplay?.SetLocked(true);
            }
        }

        /// <summary>
        /// Called when lock is cancelled or transferred away.
        /// Ignored if the ship is Dying or ReachedBase.
        /// </summary>
        public virtual void OnUnlocked()
        {
            if (_stateMachine.Unlock())
            {
                wordDisplay?.SetLocked(false);
            }
        }

        /// <summary>
        /// Called when a character is correctly typed on this ship.
        /// </summary>
        public virtual void OnLetterMatched(int typedCount)
        {
            wordDisplay?.UpdateProgress(Word, typedCount);
        }

        /// <summary>
        /// Called when the word is fully completed by typing.
        /// </summary>
        public virtual void OnWordCompleted()
        {
            if (_stateMachine.Die())
            {
                if (TypeStrike.Effects.EffectsManager.Instance != null)
                {
                    var sr = GetComponentInChildren<SpriteRenderer>();
                    Color burstColor = sr != null ? sr.color : new Color(0f, 1f, 1f);
                    TypeStrike.Effects.EffectsManager.Instance.SpawnDebrisBurst(transform.position, burstColor);
                }

                OnShipDestroyed?.Invoke(ScoreValue);
                gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Clears the static active ships registry. Helpful for EditMode test isolation.
        /// </summary>
        public static void ClearRegistry()
        {
            s_activeShips.Clear();
        }
    }
}
