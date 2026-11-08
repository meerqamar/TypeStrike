using NUnit.Framework;
using TypeStrike.Enemies;
using TypeStrike.Logic;
using TypeStrike.Player;

namespace TypeStrike.Tests.EditMode
{
    [TestFixture]
    public class ShieldProtocolTests
    {
        #region ChargeLogic Tests

        [Test]
        public void ChargeLogic_InitialChargeIsZeroAndNotCharged()
        {
            var charge = new ChargeLogic();
            Assert.AreEqual(0, charge.CurrentCharge);
            Assert.IsFalse(charge.IsCharged);
        }

        [Test]
        public void ChargeLogic_AddCleanWord_IncrementsByTen()
        {
            var charge = new ChargeLogic();
            charge.AddCleanWord();
            Assert.AreEqual(10, charge.CurrentCharge);
            Assert.IsFalse(charge.IsCharged);
        }

        [Test]
        public void ChargeLogic_Typo_DeductsTwenty_ClampedAtZero()
        {
            var charge = new ChargeLogic(initialCharge: 15);
            charge.RegisterTypo();
            Assert.AreEqual(0, charge.CurrentCharge, "Charge cannot drop below 0.");
        }

        [Test]
        public void ChargeLogic_Cancel_DeductsTen_ClampedAtZero()
        {
            var charge = new ChargeLogic(initialCharge: 25);
            charge.RegisterCancel();
            Assert.AreEqual(15, charge.CurrentCharge);

            charge.RegisterCancel();
            charge.RegisterCancel();
            Assert.AreEqual(0, charge.CurrentCharge);
        }

        [Test]
        public void ChargeLogic_PodDock_IncrementsByThirty()
        {
            var charge = new ChargeLogic();
            charge.RegisterPodDock();
            Assert.AreEqual(30, charge.CurrentCharge);
        }

        [Test]
        public void ChargeLogic_ReachingHundred_SetsIsChargedTrue()
        {
            var charge = new ChargeLogic(initialCharge: 90);
            charge.AddCleanWord();

            Assert.AreEqual(100, charge.CurrentCharge);
            Assert.IsTrue(charge.IsCharged);
        }

        [Test]
        public void ChargeLogic_ExceedingHundred_ClampsAtHundred()
        {
            var charge = new ChargeLogic(initialCharge: 95);
            charge.RegisterPodDock(); // +30

            Assert.AreEqual(100, charge.CurrentCharge, "Charge cannot exceed 100.");
            Assert.IsTrue(charge.IsCharged);
        }

        #endregion

        #region ShieldCycleLogic Tests

        [Test]
        public void ShieldCycleLogic_InitialStateIsUp()
        {
            var shield = new ShieldCycleLogic(startsUp: true);
            Assert.IsTrue(shield.IsShieldUp);
            Assert.AreEqual(0f, shield.Timer);
        }

        [Test]
        public void ShieldCycleLogic_AdvancesToDownAfterThreeSeconds()
        {
            var shield = new ShieldCycleLogic(startsUp: true);

            // Advance 2.5 seconds -> still UP
            bool flipped = shield.AdvanceTime(2.5f);
            Assert.IsFalse(flipped);
            Assert.IsTrue(shield.IsShieldUp);

            // Advance another 0.6s (total 3.1s) -> flips to DOWN
            flipped = shield.AdvanceTime(0.6f);
            Assert.IsTrue(flipped);
            Assert.IsFalse(shield.IsShieldUp);
        }

        [Test]
        public void ShieldCycleLogic_AdvancesBackToUpAfterOnePointFiveSeconds()
        {
            var shield = new ShieldCycleLogic(startsUp: false); // Starts DOWN

            // Advance 1.0s -> still DOWN
            bool flipped = shield.AdvanceTime(1.0f);
            Assert.IsFalse(flipped);
            Assert.IsFalse(shield.IsShieldUp);

            // Advance 0.6s (total 1.6s) -> flips to UP
            flipped = shield.AdvanceTime(0.6f);
            Assert.IsTrue(flipped);
            Assert.IsTrue(shield.IsShieldUp);
        }

        #endregion

        #region Rule 1 ShieldedCruiser Tests

        [Test]
        public void ShieldedCruiser_Rule1_Vulnerable_WhenShieldDown()
        {
            // S = false (shield down). Rule 1: !S || C -> true regardless of charge
            bool vulnerableNoCharge = ShieldedCruiser.CheckVulnerability(shieldUp: false, charged: false);
            bool vulnerableCharged = ShieldedCruiser.CheckVulnerability(shieldUp: false, charged: true);

            Assert.IsTrue(vulnerableNoCharge);
            Assert.IsTrue(vulnerableCharged);
        }

        [Test]
        public void ShieldedCruiser_Rule1_Vulnerable_WhenShieldUpAndCharged()
        {
            // S = true, C = true (charged). Rule 1: !S || C -> true
            bool vulnerable = ShieldedCruiser.CheckVulnerability(shieldUp: true, charged: true);
            Assert.IsTrue(vulnerable);
        }

        [Test]
        public void ShieldedCruiser_Rule1_NotVulnerable_WhenShieldUpAndNotCharged()
        {
            // S = true, C = false. Rule 1: !true || false -> false (Absorbs hit!)
            bool vulnerable = ShieldedCruiser.CheckVulnerability(shieldUp: true, charged: false);
            Assert.IsFalse(vulnerable, "When shield is UP and charge < 100, cruiser must absorb hit.");
        }

        [Test]
        public void ShieldedCruiser_DefaultValuesAreCorrect()
        {
            Assert.AreEqual(1, ShieldedCruiser.DefaultBaseDamage);
            Assert.AreEqual(100, ShieldedCruiser.DefaultScoreValue);
        }

        #endregion
    }
}

