using System;
using UnityEngine;
using TypeStrike.Core;
using TypeStrike.Data;
using TypeStrike.Logic;
using TypeStrike.Player;

namespace TypeStrike.Enemies
{
    /// <summary>
    /// Phase identifiers for the Overmind Boss encounter.
    /// </summary>
    public enum BossPhase
    {
        Phase1 = 1,
        Phase2 = 2,
        Defeated = 3
    }

    /// <summary>
    /// Pure C# state machine and damage evaluator for the Overmind Boss encounter.
    /// Manages 16-word health pool, Phase 1 Boolean shield (Rule 1: !S || C),
    /// Phase 2 Generator exposure (Rule: !S1 || !S2), and phase transitions with zero Unity types.
    /// 100% unit testable in EditMode.
    /// </summary>
    public class BossLogic
    {
        public const int MaxWords = 16;
        public const int Phase1Words = 8;
        public const int Phase2Words = 8;
        public const int PhaseScoreBonus = 500;

        public int RemainingWords { get; private set; }
        public BossPhase CurrentPhase { get; private set; }

        public bool IsPhase1ShieldUp { get; set; } = true;
        public bool Generator1Up { get; set; } = true;
        public bool Generator2Up { get; set; } = true;

        public BossLogic(int initialWords = MaxWords)
        {
            RemainingWords = initialWords;
            CurrentPhase = BossPhase.Phase1;
        }

        /// <summary>
        /// Phase 1 Boolean Shield Rule: NOT(S && !C) == !S || C.
        /// Exposed when shield is DOWN or player has 100% Charge.
        /// </summary>
        public bool IsVulnerablePhase1(bool isPlayerCharged)
        {
            return RuleEvaluator.Vulnerable(IsPhase1ShieldUp, isPlayerCharged);
        }

        /// <summary>
        /// Phase 2 Dual Generator Rule: NOT(S1 && S2) == !S1 || !S2.
        /// Exposed when at least one generator is destroyed / down.
        /// </summary>
        public bool IsExposedPhase2()
        {
            return RuleEvaluator.BossExposedPhase2(Generator1Up, Generator2Up);
        }

        /// <summary>
        /// Checks whether the boss can take damage in its current phase.
        /// </summary>
        public bool CanTakeDamage(bool isPlayerCharged)
        {
            if (CurrentPhase == BossPhase.Phase1)
            {
                return IsVulnerablePhase1(isPlayerCharged);
            }
            if (CurrentPhase == BossPhase.Phase2)
            {
                return IsExposedPhase2();
            }
            return false;
        }

        /// <summary>
        /// Registers a completed word on the boss.
        /// Decrements health if vulnerable. Advances phase at 8 words, and defeats boss at 0 words.
        /// Returns true if hit was accepted (damaged), false if absorbed.
        /// </summary>
        public bool RegisterWordDefeated(bool isPlayerCharged, out bool phaseChanged)
        {
            phaseChanged = false;

            if (!CanTakeDamage(isPlayerCharged))
            {
                return false; // Shot absorbed!
            }

            RemainingWords = Math.Max(0, RemainingWords - 1);

            if (CurrentPhase == BossPhase.Phase1 && RemainingWords <= Phase2Words)
            {
                CurrentPhase = BossPhase.Phase2;
                phaseChanged = true;
            }
            else if (RemainingWords == 0)
            {
                CurrentPhase = BossPhase.Defeated;
                phaseChanged = true;
            }

            return true;
        }

        public void Reset()
        {
            RemainingWords = MaxWords;
            CurrentPhase = BossPhase.Phase1;
            IsPhase1ShieldUp = true;
            Generator1Up = true;
            Generator2Up = true;
        }
    }

    /// <summary>
    /// Final confrontation Boss flagship.
    /// Manages two combat phases governed by Boolean laws, delegates logic to BossLogic,
    /// and triggers victory upon defeat.
    /// </summary>
    public class OvermindBoss : EnemyShip
    {
        public const int BossBaseDamage = 3;
        public const int BossScoreValue = 500;

        public override int BaseDamage => BossBaseDamage;
        public override int ScoreValue => BossScoreValue;

        [Header("Word Source")]
        [SerializeField] private WordBank wordBank;

        private readonly BossLogic _logic = new BossLogic();

        /// <summary>
        /// Raised when the boss transitions between phases: (int newPhaseNumber).
        /// </summary>
        public static event Action<int> OnBossPhaseChanged;

        /// <summary>
        /// Raised when a shot is absorbed by boss shields.
        /// </summary>
        public static event Action OnShotAbsorbed;

        public BossLogic Logic => _logic;
        public BossPhase CurrentPhase => _logic.CurrentPhase;
        public int RemainingWords => _logic.RemainingWords;

        public bool IsPlayerCharged => ChargeMeter.Instance != null && ChargeMeter.Instance.IsCharged;

        public override void OnWordCompleted()
        {
            bool hitAccepted = _logic.RegisterWordDefeated(IsPlayerCharged, out bool phaseChanged);

            if (!hitAccepted)
            {
                // Shot absorbed by boss shield!
                Debug.Log($"[OvermindBoss] Shot absorbed! Phase: {CurrentPhase}, Rule: !S || C");
                OnShotAbsorbed?.Invoke();

                if (WordDisplayComponent != null && !string.IsNullOrEmpty(Word))
                {
                    WordDisplayComponent.SetWord(Word);
                }
                return;
            }

            // Hit landed! Award letter/word completion
            Debug.Log($"[OvermindBoss] Word defeated! Words remaining: {RemainingWords}/{BossLogic.MaxWords}");

            if (phaseChanged)
            {
                OnBossPhaseChanged?.Invoke((int)CurrentPhase);

                if (ScoreTracker.Instance != null)
                {
                    ScoreTracker.Instance.AddBonusPoints(BossLogic.PhaseScoreBonus);
                }

                if (CurrentPhase == BossPhase.Defeated)
                {
                    HandleDefeat();
                    return;
                }
            }

            // Assign next word from WordBank for subsequent typing
            AssignNextWord();
        }

        private void AssignNextWord()
        {
            if (wordBank != null)
            {
                string nextWord = wordBank.GetWord(4, 6);
                if (!string.IsNullOrEmpty(nextWord))
                {
                    SetWord(nextWord);
                    return;
                }
            }

            // Fallback word if bank is unassigned
            SetWord("matrix");
        }

        private void HandleDefeat()
        {
            Debug.Log("[OvermindBoss] BOSS DEFEATED! Triggering Game Victory.");

            if (GameManager.Instance != null)
            {
                GameManager.Instance.HandleGameWon();
            }

            gameObject.SetActive(false);
        }
    }
}
