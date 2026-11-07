using NUnit.Framework;
using TypeStrike.Core;

namespace TypeStrike.Tests.EditMode
{
    [TestFixture]
    public class HullTrackerTests
    {
        [Test]
        public void InitialHull_IsEight()
        {
            var tracker = new HullTracker();
            Assert.AreEqual(8, tracker.CurrentHull);
            Assert.AreEqual(HullTracker.MaxHull, tracker.CurrentHull);
            Assert.IsFalse(tracker.IsDepleted);
        }

        [Test]
        public void TakeDamage_Standard_ReducesHull()
        {
            var tracker = new HullTracker();
            bool lethal = tracker.TakeDamage(2);

            Assert.IsFalse(lethal);
            Assert.AreEqual(6, tracker.CurrentHull);
            Assert.IsFalse(tracker.IsDepleted);
        }

        [Test]
        public void TakeDamage_MultipleTimes_ReducesAccurately()
        {
            var tracker = new HullTracker();
            tracker.TakeDamage(1); // Scout
            tracker.TakeDamage(1); // Raider
            tracker.TakeDamage(2); // Tank

            Assert.AreEqual(4, tracker.CurrentHull);
            Assert.IsFalse(tracker.IsDepleted);
        }

        [Test]
        public void TakeDamage_Excessive_ClampsAtZero()
        {
            var tracker = new HullTracker();
            bool lethal = tracker.TakeDamage(10);

            Assert.IsTrue(lethal);
            Assert.AreEqual(0, tracker.CurrentHull);
            Assert.IsTrue(tracker.IsDepleted);
        }

        [Test]
        public void TakeDamage_NegativeOrZero_IsIgnored()
        {
            var tracker = new HullTracker();
            Assert.IsFalse(tracker.TakeDamage(0));
            Assert.IsFalse(tracker.TakeDamage(-3));
            Assert.AreEqual(8, tracker.CurrentHull);
        }

        [Test]
        public void TakeDamage_ReachingZero_ReportsDepletionOnce()
        {
            var tracker = new HullTracker();
            tracker.TakeDamage(7); // hull is 1

            bool firstDepletion = tracker.TakeDamage(1); // hull is 0
            Assert.IsTrue(firstDepletion);
            Assert.AreEqual(0, tracker.CurrentHull);

            // Subsequent hits while at 0 should not re-report depletion
            bool secondDepletion = tracker.TakeDamage(2);
            Assert.IsFalse(secondDepletion);
            Assert.AreEqual(0, tracker.CurrentHull);
        }

        [Test]
        public void TakeDamage_ExactLethalHit_ReportsDepletion()
        {
            var tracker = new HullTracker();
            bool lethal = tracker.TakeDamage(8);

            Assert.IsTrue(lethal);
            Assert.AreEqual(0, tracker.CurrentHull);
            Assert.IsTrue(tracker.IsDepleted);
        }

        [Test]
        public void Reset_RestoresHullToEight_AndClearsDepletionFlag()
        {
            var tracker = new HullTracker();
            tracker.TakeDamage(8);
            Assert.IsTrue(tracker.IsDepleted);

            tracker.Reset();
            Assert.AreEqual(8, tracker.CurrentHull);
            Assert.IsFalse(tracker.IsDepleted);

            // Depletion should now be reportable again on subsequent lethal damage
            bool lethalAfterReset = tracker.TakeDamage(8);
            Assert.IsTrue(lethalAfterReset);
        }
    }
}

