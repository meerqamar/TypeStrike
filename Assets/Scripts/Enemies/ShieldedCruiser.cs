using System;
using UnityEngine;
using TypeStrike.Logic;
using TypeStrike.Player;

namespace TypeStrike.Enemies
{
    /// <summary>
    /// Shielded Cruiser: heavy warship equipped with a Boolean energy shield.
    /// Implements Rule 1: Vulnerable(S, C) = !S || C per AGENTS.md.
    /// When shield is up and player is not charged, shots are absorbed without taking damage.
    /// </summary>
    public class ShieldedCruiser : EnemyShip
    {
        public const int DefaultBaseDamage = 1;
        public const int DefaultScoreValue = 100;

        public override int BaseDamage => DefaultBaseDamage;
        public override int ScoreValue => DefaultScoreValue;

        [Header("Shield System")]
        [SerializeField] private ShieldController shieldController;

        /// <summary>
        /// Raised when an absorbed hit occurs on a non-vulnerable shielded cruiser.
        /// Triggers combo drop (-1 step) and RelayAI hint mechanics.
        /// </summary>
        public static event Action OnShotAbsorbed;

        public bool IsShieldUp => shieldController != null && shieldController.IsShieldUp;
        public bool IsPlayerCharged => ChargeMeter.Instance != null && ChargeMeter.Instance.IsCharged;

        /// <summary>
        /// Boolean Shield Protocol Rule 1: NOT(S && !C) == !S || C.
        /// Ship is vulnerable if shield is DOWN OR player has full 100% Charge.
        /// Must always delegate to RuleEvaluator.
        /// </summary>
        public bool IsVulnerable => RuleEvaluator.Vulnerable(IsShieldUp, IsPlayerCharged);

        /// <summary>
        /// Pure static helper for testing Rule 1 evaluation without a scene.
        /// </summary>
        public static bool CheckVulnerability(bool shieldUp, bool charged)
        {
            return RuleEvaluator.Vulnerable(shieldUp, charged);
        }

        public override void OnWordCompleted()
        {
            // Evaluate Boolean Shield Rule 1
            if (IsVulnerable)
            {
                // Vulnerable: proceed with normal destruction and award score
                base.OnWordCompleted();
            }
            else
            {
                // NOT Vulnerable: absorb the hit!
                HandleAbsorbedHit();
            }
        }

        private void HandleAbsorbedHit()
        {
            Debug.Log($"[Shielded Cruiser] Shot ABSORBED by Boolean Shield! Rule: !S || C (S={IsShieldUp}, C={IsPlayerCharged})");

            OnShotAbsorbed?.Invoke();

            // Reset word progress display on ship
            if (WordDisplayComponent != null && !string.IsNullOrEmpty(Word))
            {
                WordDisplayComponent.SetWord(Word);
            }
        }
    }
}
