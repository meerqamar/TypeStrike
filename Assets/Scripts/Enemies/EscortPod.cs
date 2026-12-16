using System;
using UnityEngine;
using TypeStrike.Logic;

namespace TypeStrike.Enemies
{
    /// <summary>
    /// Allied escort craft descending toward the player base.
    /// Implements Rule 3: NoPenalty(W, A) = !W || !A.
    /// If destroyed by player typing (friendly fire): Hull -1, combo reset, raises OnAllyDestroyed.
    /// If safely reaching base (docking): awards +50 points and +30 Charge, raises OnPodDocked.
    /// </summary>
    public class EscortPod : EnemyShip
    {
        public const int DefaultBaseDamage = 0; // Allies do not damage player base on breach
        public const int DefaultScoreValue = 0; // Destroying an ally gives no score
        public const int DockBonusPoints = 50;  // Score bonus on safe docking
        public const int DockChargeBonus = 30;  // Charge meter bonus on safe docking

        public override int BaseDamage => DefaultBaseDamage;
        public override int ScoreValue => DefaultScoreValue;

        /// <summary>
        /// Raised when an escort pod is destroyed by player typing.
        /// Triggers player hull penalty (-1) and combo reset.
        /// </summary>
        public static event Action OnAllyDestroyed;

        /// <summary>
        /// Raised when an escort pod safely reaches the base line.
        /// Triggers score bonus (+50) and player charge bonus (+30).
        /// </summary>
        public static event Action OnPodDocked;

        protected override void Start()
        {
            base.Start();
            if (WordDisplayComponent != null)
            {
                WordDisplayComponent.SetAllyStyle(true);
            }
        }

        public override void SetWord(string newWord)
        {
            if (WordDisplayComponent != null)
            {
                WordDisplayComponent.SetAllyStyle(true);
            }
            base.SetWord(newWord);
        }

        /// <summary>
        /// Evaluates Boolean Rule 3: NOT(W && A) == !W || !A.
        /// Returns true if no friendly fire penalty applies, false if penalty should apply.
        /// </summary>
        public static bool EvaluateNoPenalty(bool wordCompleted, bool targetIsAlly)
        {
            return RuleEvaluator.NoPenalty(wordCompleted, targetIsAlly);
        }

        /// <summary>
        /// Called when the word is fully completed on this ship by typing.
        /// Evaluates Rule 3 friendly fire penalty.
        /// </summary>
        public override void OnWordCompleted()
        {
            // Rule 3: NoPenalty = !W || !A.
            // When word is typed on an ally (W=true, A=true), NoPenalty is false -> friendly fire!
            bool noPenalty = EvaluateNoPenalty(wordCompleted: true, targetIsAlly: true);

            if (!noPenalty)
            {
                Debug.LogWarning("[Friendly Fire] Player destroyed an allied Escort Pod! Hull -1, combo reset.");
                OnAllyDestroyed?.Invoke();
            }

            // Mark ship as destroyed and deactivate
            base.OnWordCompleted();
        }

        /// <summary>
        /// Called when the escort pod crosses the base line.
        /// Instead of damaging the base, it docks safely to deliver points and charge.
        /// </summary>
        protected override void HandleReachedBase()
        {
            // Pod safely reached the base line
            Debug.Log("[Escort Pod] Allied Pod safely docked at base! +50 Points, +30 Charge.");
            OnPodDocked?.Invoke();

            gameObject.SetActive(false);
        }
    }
}
