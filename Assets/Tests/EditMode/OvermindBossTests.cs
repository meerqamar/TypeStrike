using NUnit.Framework;
using TypeStrike.Core;
using TypeStrike.Enemies;

namespace TypeStrike.Tests.EditMode
{
    [TestFixture]
    public class OvermindBossTests
    {
        [Test]
        public void BossLogic_InitialState_IsPhase1With16Words()
        {
            var boss = new BossLogic();

            Assert.AreEqual(BossPhase.Phase1, boss.CurrentPhase);
            Assert.AreEqual(16, boss.RemainingWords);
            Assert.IsTrue(boss.IsPhase1ShieldUp);
        }

        [Test]
        public void BossLogic_Phase1_ShieldUpAndUncharged_AbsorbsHit()
        {
            var boss = new BossLogic();
            boss.IsPhase1ShieldUp = true;

            bool canDamage = boss.CanTakeDamage(isPlayerCharged: false);
            bool landed = boss.RegisterWordDefeated(isPlayerCharged: false, out bool phaseChanged);

            Assert.IsFalse(canDamage, "Boss must be invulnerable when shield is UP and charge < 100%.");
            Assert.IsFalse(landed, "Hit must be absorbed.");
            Assert.IsFalse(phaseChanged);
            Assert.AreEqual(16, boss.RemainingWords);
        }

        [Test]
        public void BossLogic_Phase1_ShieldDown_TakesDamage()
        {
            var boss = new BossLogic();
            boss.IsPhase1ShieldUp = false;

            bool canDamage = boss.CanTakeDamage(isPlayerCharged: false);
            bool landed = boss.RegisterWordDefeated(isPlayerCharged: false, out bool phaseChanged);

            Assert.IsTrue(canDamage);
            Assert.IsTrue(landed);
            Assert.IsFalse(phaseChanged);
            Assert.AreEqual(15, boss.RemainingWords);
        }

        [Test]
        public void BossLogic_Phase1_ShieldUp_Charged_TakesDamage()
        {
            var boss = new BossLogic();
            boss.IsPhase1ShieldUp = true;

            // Rule 1: !S || C evaluates to true when C is true
            bool canDamage = boss.CanTakeDamage(isPlayerCharged: true);
            bool landed = boss.RegisterWordDefeated(isPlayerCharged: true, out bool phaseChanged);

            Assert.IsTrue(canDamage, "Rule 1 (!S || C) allows full charge to penetrate shield.");
            Assert.IsTrue(landed);
            Assert.AreEqual(15, boss.RemainingWords);
        }

        [Test]
        public void BossLogic_Phase1_Depleting8Words_TransitionsToPhase2()
        {
            var boss = new BossLogic();
            boss.IsPhase1ShieldUp = false;

            bool phaseChanged = false;
            for (int i = 0; i < 8; i++)
            {
                boss.RegisterWordDefeated(isPlayerCharged: false, out phaseChanged);
            }

            Assert.IsTrue(phaseChanged, "Phase change must trigger when Phase 1 words deplete.");
            Assert.AreEqual(BossPhase.Phase2, boss.CurrentPhase);
            Assert.AreEqual(8, boss.RemainingWords);
        }

        [Test]
        public void BossLogic_Phase2_BothGeneratorsUp_AbsorbsHits()
        {
            var boss = new BossLogic(initialWords: 8);
            boss.RegisterWordDefeated(isPlayerCharged: true, out _); // transition to Phase 2
            Assert.AreEqual(BossPhase.Phase2, boss.CurrentPhase);

            boss.Generator1Up = true;
            boss.Generator2Up = true;

            // Rule: BossExposedPhase2(S1, S2) = !S1 || !S2
            Assert.IsFalse(boss.IsExposedPhase2());
            Assert.IsFalse(boss.CanTakeDamage(isPlayerCharged: false));
        }

        [Test]
        public void BossLogic_Phase2_OneGeneratorDown_IsExposed()
        {
            var boss = new BossLogic(initialWords: 8);
            boss.RegisterWordDefeated(isPlayerCharged: true, out _);
            Assert.AreEqual(BossPhase.Phase2, boss.CurrentPhase);

            boss.Generator1Up = false; // S1 down!
            boss.Generator2Up = true;

            Assert.IsTrue(boss.IsExposedPhase2(), "Boss exposed when at least one generator is down.");
            Assert.IsTrue(boss.CanTakeDamage(isPlayerCharged: false));
        }

        [Test]
        public void BossLogic_DefeatingAllWords_TransitionsToDefeated()
        {
            var boss = new BossLogic(initialWords: 8);
            boss.RegisterWordDefeated(isPlayerCharged: true, out _); // enters Phase 2 (7 words remaining)
            boss.Generator1Up = false; // exposed

            bool phaseChanged = false;
            while (boss.RemainingWords > 0)
            {
                boss.RegisterWordDefeated(isPlayerCharged: false, out phaseChanged);
            }

            Assert.IsTrue(phaseChanged);
            Assert.AreEqual(0, boss.RemainingWords);
            Assert.AreEqual(BossPhase.Defeated, boss.CurrentPhase);
        }

        [Test]
        public void GameFlowStateMachine_GameWon_TransitionsPlayingToWon()
        {
            var stateMachine = new GameFlowStateMachine(GameFlowState.Playing);

            bool won = stateMachine.GameWon();

            Assert.IsTrue(won);
            Assert.AreEqual(GameFlowState.Won, stateMachine.CurrentState);

            // Arcade retry from Won -> Playing
            bool restarted = stateMachine.Restart();
            Assert.IsTrue(restarted);
            Assert.AreEqual(GameFlowState.Playing, stateMachine.CurrentState);
        }
    }
}

