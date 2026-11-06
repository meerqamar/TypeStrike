using NUnit.Framework;
using TypeStrike.Logic;

namespace TypeStrike.Tests
{
    public class RuleEvaluatorTests
    {
        static readonly bool[] B = { false, true };

        [Test]
        public void Rule1_SimplifiedEqualsOriginal_ForAllRows()
        {
            foreach (var s in B) foreach (var c in B)
                Assert.AreEqual(RuleEvaluator.VulnerableOriginal(s, c), RuleEvaluator.Vulnerable(s, c), $"S={s} C={c}");
        }

        [Test]
        public void Rule1_TruthTable_OnlyShieldUpAndNotChargedIsBlocked()
        {
            Assert.IsTrue(RuleEvaluator.Vulnerable(false, false));
            Assert.IsTrue(RuleEvaluator.Vulnerable(false, true));
            Assert.IsFalse(RuleEvaluator.Vulnerable(true, false));
            Assert.IsTrue(RuleEvaluator.Vulnerable(true, true));
        }

        [Test]
        public void Rule2_SimplifiedEqualsOriginal_ForAllRows()
        {
            foreach (var f in B) foreach (var b in B)
                Assert.AreEqual(RuleEvaluator.SpawnAllowedOriginal(f, b), RuleEvaluator.SpawnAllowed(f, b), $"F={f} B={b}");
        }

        [Test]
        public void Rule2_TruthTable_OnlyEmptyScreenNoBossAllowsSpawn()
        {
            Assert.IsTrue(RuleEvaluator.SpawnAllowed(false, false));
            Assert.IsFalse(RuleEvaluator.SpawnAllowed(false, true));
            Assert.IsFalse(RuleEvaluator.SpawnAllowed(true, false));
            Assert.IsFalse(RuleEvaluator.SpawnAllowed(true, true));
        }

        [Test]
        public void Rule3_SimplifiedEqualsOriginal_ForAllRows()
        {
            foreach (var w in B) foreach (var a in B)
                Assert.AreEqual(RuleEvaluator.NoPenaltyOriginal(w, a), RuleEvaluator.NoPenalty(w, a), $"W={w} A={a}");
        }

        [Test]
        public void Rule3_TruthTable_PenaltyOnlyWhenWordDoneOnAlly()
        {
            Assert.IsTrue(RuleEvaluator.NoPenalty(false, false));
            Assert.IsTrue(RuleEvaluator.NoPenalty(false, true));
            Assert.IsTrue(RuleEvaluator.NoPenalty(true, false));
            Assert.IsFalse(RuleEvaluator.NoPenalty(true, true));
        }

        [Test]
        public void BossPhase2_SimplifiedEqualsOriginal_ForAllRows()
        {
            foreach (var s1 in B) foreach (var s2 in B)
                Assert.AreEqual(RuleEvaluator.BossExposedPhase2Original(s1, s2), RuleEvaluator.BossExposedPhase2(s1, s2), $"S1={s1} S2={s2}");
        }

        [Test]
        public void BossPhase2_TruthTable_ExposedWhenAtLeastOneGeneratorDown()
        {
            Assert.IsTrue(RuleEvaluator.BossExposedPhase2(false, false));
            Assert.IsTrue(RuleEvaluator.BossExposedPhase2(false, true));
            Assert.IsTrue(RuleEvaluator.BossExposedPhase2(true, false));
            Assert.IsFalse(RuleEvaluator.BossExposedPhase2(true, true));
        }

        [Test]
        public void BossPhase3_SimplifiedEqualsOriginal_ForAllRows()
        {
            foreach (var s1 in B) foreach (var s2 in B)
                Assert.AreEqual(RuleEvaluator.BossExposedPhase3Original(s1, s2), RuleEvaluator.BossExposedPhase3(s1, s2), $"S1={s1} S2={s2}");
        }

        [Test]
        public void BossPhase3_TruthTable_ExposedOnlyWhenBothGeneratorsDown()
        {
            Assert.IsTrue(RuleEvaluator.BossExposedPhase3(false, false));
            Assert.IsFalse(RuleEvaluator.BossExposedPhase3(false, true));
            Assert.IsFalse(RuleEvaluator.BossExposedPhase3(true, false));
            Assert.IsFalse(RuleEvaluator.BossExposedPhase3(true, true));
        }

        [Test]
        public void LockOn_NotEligibleIsExactComplementOfEligible_ForAll8Rows()
        {
            foreach (var l in B) foreach (var v in B) foreach (var m in B)
            {
                Assert.AreNotEqual(RuleEvaluator.Eligible(l, v, m), RuleEvaluator.NotEligible(l, v, m), $"L={l} V={v} M={m}");
                Assert.AreEqual(l && v && m, RuleEvaluator.Eligible(l, v, m));
            }
        }
    }
}
