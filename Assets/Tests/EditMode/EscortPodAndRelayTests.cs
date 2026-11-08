using NUnit.Framework;
using TypeStrike.Core;
using TypeStrike.Enemies;
using TypeStrike.Logic;
using TypeStrike.Player;
using TypeStrike.UI;

namespace TypeStrike.Tests.EditMode
{
    [TestFixture]
    public class EscortPodAndRelayTests
    {
        // ---------------------------------------------------------------------
        // Rule 3: De Morgan & Truth Table Tests
        // ---------------------------------------------------------------------

        [TestCase(false, false, ExpectedResult = true)]
        [TestCase(false, true, ExpectedResult = true)]
        [TestCase(true, false, ExpectedResult = true)]
        [TestCase(true, true, ExpectedResult = false)]
        public bool RuleEvaluator_NoPenalty_TruthTable(bool wordDone, bool targetIsAlly)
        {
            // NOT(W AND A) == !W || !A
            return RuleEvaluator.NoPenalty(wordDone, targetIsAlly);
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void RuleEvaluator_NoPenalty_MatchesOriginalDeMorgan(bool wordDone, bool targetIsAlly)
        {
            bool simplified = RuleEvaluator.NoPenalty(wordDone, targetIsAlly);
            bool original = RuleEvaluator.NoPenaltyOriginal(wordDone, targetIsAlly);

            Assert.AreEqual(original, simplified,
                $"De Morgan equivalence mismatch for W={wordDone}, A={targetIsAlly}");
        }

        [Test]
        public void EscortPod_EvaluateNoPenalty_DelegatesToRuleEvaluator()
        {
            Assert.IsTrue(EscortPod.EvaluateNoPenalty(wordCompleted: false, targetIsAlly: true));
            Assert.IsFalse(EscortPod.EvaluateNoPenalty(wordCompleted: true, targetIsAlly: true));
        }

        // ---------------------------------------------------------------------
        // EscortPod Gameplay Metrics & Penalty Tests
        // ---------------------------------------------------------------------

        [Test]
        public void EscortPod_Destroyed_ResetsComboAndCleanWordStreak()
        {
            var calc = new ScoreCalculator();

            // Build combo to x2 with clean streak
            for (int i = 0; i < 5; i++)
            {
                calc.RegisterLetterTyped('a', true);
                calc.RegisterWordCompleted();
            }
            Assert.AreEqual(2, calc.ComboMultiplier);
            Assert.AreEqual(5, calc.CleanWordsStreak);

            // Friendly fire: player destroys ally
            calc.RegisterAllyDestroyed();

            Assert.AreEqual(1, calc.ComboMultiplier, "Friendly fire must reset combo to x1.");
            Assert.AreEqual(0, calc.CleanWordsStreak, "Friendly fire must reset clean word streak to 0.");
        }

        [Test]
        public void EscortPod_Docking_Awards50BonusPoints()
        {
            var calc = new ScoreCalculator();
            int initialScore = calc.Score;

            calc.AddBonusPoints(EscortPod.DockBonusPoints);

            Assert.AreEqual(50, EscortPod.DockBonusPoints);
            Assert.AreEqual(initialScore + 50, calc.Score);
        }

        [Test]
        public void EscortPod_Docking_Awards30ChargeClampedAt100()
        {
            var charge = new ChargeLogic(initialCharge: 80);

            charge.RegisterPodDock();

            Assert.AreEqual(30, EscortPod.DockChargeBonus);
            Assert.AreEqual(100, charge.CurrentCharge, "Charge must clamp to 100 on pod docking.");
            Assert.IsTrue(charge.IsCharged);
        }

        // ---------------------------------------------------------------------
        // RelayAI Contextual Advice & Hit Tracking Tests
        // ---------------------------------------------------------------------

        [Test]
        public void RelayAILogic_AbsorbedHits_ReturnsHintAt3AndReminderAt5()
        {
            var logic = new RelayAILogic();
            int shipId = 101;

            // Hits 1 & 2: silent
            Assert.IsNull(logic.RegisterAbsorbedHit(shipId));
            Assert.IsNull(logic.RegisterAbsorbedHit(shipId));

            // Hit 3: Tactical Hint
            string hintAt3 = logic.RegisterAbsorbedHit(shipId);
            Assert.IsNotNull(hintAt3);
            Assert.AreEqual(RelayAILogic.ThreeHitsHint, hintAt3);

            // Hit 4: silent
            Assert.IsNull(logic.RegisterAbsorbedHit(shipId));

            // Hit 5: Boolean Rule Reminder
            string reminderAt5 = logic.RegisterAbsorbedHit(shipId);
            Assert.IsNotNull(reminderAt5);
            Assert.AreEqual(RelayAILogic.FiveHitsReminder, reminderAt5);

            // Hit 6: silent
            Assert.IsNull(logic.RegisterAbsorbedHit(shipId));
        }

        [Test]
        public void RelayAILogic_CruiserEncounter_BroadcastsOnce()
        {
            var logic = new RelayAILogic();

            string first = logic.RegisterCruiserEncounter();
            string second = logic.RegisterCruiserEncounter();

            Assert.AreEqual(RelayAILogic.CruiserEncounterTip, first);
            Assert.IsNull(second, "Subsequent encounters must not repeat the first-time tip.");
            Assert.IsTrue(logic.CruiserSeen);
        }

        [Test]
        public void RelayAILogic_EscortPodEncounter_BroadcastsOnce()
        {
            var logic = new RelayAILogic();

            string first = logic.RegisterEscortPodEncounter();
            string second = logic.RegisterEscortPodEncounter();

            Assert.AreEqual(RelayAILogic.EscortPodEncounterTip, first);
            Assert.IsNull(second, "Subsequent encounters must not repeat the first-time tip.");
            Assert.IsTrue(logic.EscortPodSeen);
        }

        [Test]
        public void RelayAILogic_Reset_ClearsAllHitsAndEncounters()
        {
            var logic = new RelayAILogic();
            logic.RegisterAbsorbedHit(1);
            logic.RegisterCruiserEncounter();
            logic.RegisterEscortPodEncounter();

            logic.Reset();

            Assert.AreEqual(0, logic.GetAbsorbedHits(1));
            Assert.IsFalse(logic.CruiserSeen);
            Assert.IsFalse(logic.EscortPodSeen);
        }
    }
}

