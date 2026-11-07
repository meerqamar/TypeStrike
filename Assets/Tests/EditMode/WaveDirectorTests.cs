using System.Collections.Generic;
using NUnit.Framework;
using TypeStrike.Waves;

namespace TypeStrike.Tests.EditMode
{
    [TestFixture]
    public class WaveDirectorTests
    {
        [Test]
        public void SpawnAllowed_WhenUnderTwelveShipsAndNoBoss_ReturnsTrue()
        {
            Assert.IsTrue(WaveDirector.CheckSpawnAllowed(activeShipCount: 0, bossActive: false));
            Assert.IsTrue(WaveDirector.CheckSpawnAllowed(activeShipCount: 5, bossActive: false));
            Assert.IsTrue(WaveDirector.CheckSpawnAllowed(activeShipCount: 11, bossActive: false));
        }

        [Test]
        public void SpawnAllowed_WhenTwelveOrMoreShips_ReturnsFalse()
        {
            // Rule 2: Screen is full when active count >= 12
            Assert.IsFalse(WaveDirector.CheckSpawnAllowed(activeShipCount: 12, bossActive: false));
            Assert.IsFalse(WaveDirector.CheckSpawnAllowed(activeShipCount: 15, bossActive: false));
        }

        [Test]
        public void SpawnAllowed_WhenBossIsActive_ReturnsFalse()
        {
            // Rule 2: NOT(F || B) == !F && !B. Spawning forbidden when boss is active
            Assert.IsFalse(WaveDirector.CheckSpawnAllowed(activeShipCount: 2, bossActive: true));
        }

        [Test]
        public void CheckWaveCleared_WhenAllSpawnedAndNoShipsRemain_ReturnsTrue()
        {
            bool cleared = WaveDirector.CheckWaveCleared(spawnedCount: 10, totalWaveEnemies: 10, activeLivingShips: 0);
            Assert.IsTrue(cleared);
        }

        [Test]
        public void CheckWaveCleared_WhenShipsStillAlive_ReturnsFalse()
        {
            bool cleared = WaveDirector.CheckWaveCleared(spawnedCount: 10, totalWaveEnemies: 10, activeLivingShips: 2);
            Assert.IsFalse(cleared);
        }

        [Test]
        public void CheckWaveCleared_WhenSpawningNotFinished_ReturnsFalse()
        {
            bool cleared = WaveDirector.CheckWaveCleared(spawnedCount: 5, totalWaveEnemies: 10, activeLivingShips: 0);
            Assert.IsFalse(cleared);
        }

        [Test]
        public void GetActiveFirstLetters_EmptyOrNullList_ReturnsEmpty()
        {
            var emptyResult = EnemyFactory.GetActiveFirstLetters(null);
            Assert.AreEqual(0, emptyResult.Count);

            var emptyListResult = EnemyFactory.GetActiveFirstLetters(new List<Enemies.EnemyShip>());
            Assert.AreEqual(0, emptyListResult.Count);
        }
    }
}

