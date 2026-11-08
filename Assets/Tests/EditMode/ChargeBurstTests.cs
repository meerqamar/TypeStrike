using NUnit.Framework;
using TypeStrike.Input;
using TypeStrike.Player;

namespace TypeStrike.Tests.EditMode
{
    [TestFixture]
    public class ChargeBurstTests
    {
        [TestCase(0, ExpectedResult = false)]
        [TestCase(50, ExpectedResult = false)]
        [TestCase(99, ExpectedResult = false)]
        [TestCase(100, ExpectedResult = true)]
        public bool ChargeBurstLogic_CanExecuteBurst_RequiresFullCharge(int charge)
        {
            return ChargeBurstLogic.CanExecuteBurst(charge);
        }

        [Test]
        public void ChargeBurstLogic_IsEligibleTarget_LowerHalfNonBossAlive_ReturnsTrue()
        {
            // Y <= 0, non-boss, alive
            Assert.IsTrue(ChargeBurstLogic.IsEligibleTarget(yPosition: -2.0f, isBoss: false, isAlive: true));
            Assert.IsTrue(ChargeBurstLogic.IsEligibleTarget(yPosition: 0.0f, isBoss: false, isAlive: true));
        }

        [Test]
        public void ChargeBurstLogic_IsEligibleTarget_UpperHalf_ReturnsFalse()
        {
            // Y > 0 must not be destroyed by Charge Burst
            Assert.IsFalse(ChargeBurstLogic.IsEligibleTarget(yPosition: 0.1f, isBoss: false, isAlive: true));
            Assert.IsFalse(ChargeBurstLogic.IsEligibleTarget(yPosition: 4.5f, isBoss: false, isAlive: true));
        }

        [Test]
        public void ChargeBurstLogic_IsEligibleTarget_BossShip_IsImmune()
        {
            // Boss is immune to Charge Burst even if in lower half
            Assert.IsFalse(ChargeBurstLogic.IsEligibleTarget(yPosition: -1.5f, isBoss: true, isAlive: true));
            Assert.IsFalse(ChargeBurstLogic.IsEligibleTarget(yPosition: 0.0f, isBoss: true, isAlive: true));
        }

        [Test]
        public void ChargeBurstLogic_IsEligibleTarget_DeadShip_ReturnsFalse()
        {
            // Dead ships are already eliminated
            Assert.IsFalse(ChargeBurstLogic.IsEligibleTarget(yPosition: -2.0f, isBoss: false, isAlive: false));
        }

        [Test]
        public void ChargeLogic_ConsumeChargeBurst_ResetsChargeToZero()
        {
            var charge = new ChargeLogic(initialCharge: 100);
            Assert.IsTrue(charge.IsCharged);

            charge.ConsumeChargeBurst();

            Assert.AreEqual(0, charge.CurrentCharge);
            Assert.IsFalse(charge.IsCharged);
        }
    }
}

