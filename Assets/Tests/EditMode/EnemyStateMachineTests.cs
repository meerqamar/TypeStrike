using NUnit.Framework;
using TypeStrike.Enemies;

namespace TypeStrike.Tests
{
    public class EnemyStateMachineTests
    {
        [Test]
        public void InitialState_IsSpawning_AliveAndCannotMove()
        {
            var sm = new EnemyStateMachine();

            Assert.AreEqual(EnemyState.Spawning, sm.CurrentState);
            Assert.IsTrue(sm.IsAlive);
            Assert.IsFalse(sm.CanMove);
        }

        [Test]
        public void Spawning_StartDescent_TransitionsToDescending()
        {
            var sm = new EnemyStateMachine();

            bool transitioned = sm.StartDescent();

            Assert.IsTrue(transitioned);
            Assert.AreEqual(EnemyState.Descending, sm.CurrentState);
            Assert.IsTrue(sm.IsAlive);
            Assert.IsTrue(sm.CanMove);
        }

        [Test]
        public void Spawning_Lock_IsIgnored_RemainsSpawning()
        {
            var sm = new EnemyStateMachine();

            bool locked = sm.Lock();

            Assert.IsFalse(locked);
            Assert.AreEqual(EnemyState.Spawning, sm.CurrentState);
        }

        [Test]
        public void Spawning_Unlock_IsIgnored_RemainsSpawning()
        {
            var sm = new EnemyStateMachine();

            bool unlocked = sm.Unlock();

            Assert.IsFalse(unlocked);
            Assert.AreEqual(EnemyState.Spawning, sm.CurrentState);
        }

        [Test]
        public void Spawning_ReachBase_TransitionsToReachedBase()
        {
            var sm = new EnemyStateMachine();

            bool reached = sm.ReachBase();

            Assert.IsTrue(reached);
            Assert.AreEqual(EnemyState.ReachedBase, sm.CurrentState);
            Assert.IsFalse(sm.IsAlive);
        }

        [Test]
        public void Spawning_Die_TransitionsToDying()
        {
            var sm = new EnemyStateMachine();

            bool died = sm.Die();

            Assert.IsTrue(died);
            Assert.AreEqual(EnemyState.Dying, sm.CurrentState);
            Assert.IsFalse(sm.IsAlive);
        }

        [Test]
        public void Descending_Lock_TransitionsToLocked()
        {
            var sm = new EnemyStateMachine();
            sm.StartDescent();

            bool locked = sm.Lock();

            Assert.IsTrue(locked);
            Assert.AreEqual(EnemyState.Locked, sm.CurrentState);
            Assert.IsTrue(sm.CanMove);
        }

        [Test]
        public void Descending_Unlock_IsIgnored_RemainsDescending()
        {
            var sm = new EnemyStateMachine();
            sm.StartDescent();

            bool unlocked = sm.Unlock();

            Assert.IsFalse(unlocked);
            Assert.AreEqual(EnemyState.Descending, sm.CurrentState);
        }

        [Test]
        public void Descending_ReachBase_TransitionsToReachedBase()
        {
            var sm = new EnemyStateMachine();
            sm.StartDescent();

            bool reached = sm.ReachBase();

            Assert.IsTrue(reached);
            Assert.AreEqual(EnemyState.ReachedBase, sm.CurrentState);
            Assert.IsFalse(sm.IsAlive);
        }

        [Test]
        public void Descending_Die_TransitionsToDying()
        {
            var sm = new EnemyStateMachine();
            sm.StartDescent();

            bool died = sm.Die();

            Assert.IsTrue(died);
            Assert.AreEqual(EnemyState.Dying, sm.CurrentState);
            Assert.IsFalse(sm.IsAlive);
        }

        [Test]
        public void Locked_Unlock_TransitionsBackToDescending()
        {
            var sm = new EnemyStateMachine();
            sm.StartDescent();
            sm.Lock();

            bool unlocked = sm.Unlock();

            Assert.IsTrue(unlocked);
            Assert.AreEqual(EnemyState.Descending, sm.CurrentState);
            Assert.IsTrue(sm.CanMove);
        }

        [Test]
        public void Locked_Lock_IsIgnored_RemainsLocked()
        {
            var sm = new EnemyStateMachine();
            sm.StartDescent();
            sm.Lock();

            bool secondLock = sm.Lock();

            Assert.IsFalse(secondLock);
            Assert.AreEqual(EnemyState.Locked, sm.CurrentState);
        }

        [Test]
        public void Locked_ReachBase_TransitionsToReachedBase()
        {
            var sm = new EnemyStateMachine();
            sm.StartDescent();
            sm.Lock();

            bool reached = sm.ReachBase();

            Assert.IsTrue(reached);
            Assert.AreEqual(EnemyState.ReachedBase, sm.CurrentState);
            Assert.IsFalse(sm.IsAlive);
        }

        [Test]
        public void Locked_Die_TransitionsToDying()
        {
            var sm = new EnemyStateMachine();
            sm.StartDescent();
            sm.Lock();

            bool died = sm.Die();

            Assert.IsTrue(died);
            Assert.AreEqual(EnemyState.Dying, sm.CurrentState);
            Assert.IsFalse(sm.IsAlive);
        }

        [Test]
        public void Idempotency_RepeatedDie_SecondCallIsIgnored()
        {
            var sm = new EnemyStateMachine();
            sm.StartDescent();

            bool firstDie = sm.Die();
            Assert.IsTrue(firstDie);
            Assert.AreEqual(EnemyState.Dying, sm.CurrentState);

            bool secondDie = sm.Die();
            Assert.IsFalse(secondDie);
            Assert.AreEqual(EnemyState.Dying, sm.CurrentState);
        }

        [Test]
        public void TerminalState_Dying_IgnoresAllTriggers_NeverTransitionsToReachedBase()
        {
            var sm = new EnemyStateMachine();
            sm.StartDescent();
            sm.Die();

            Assert.AreEqual(EnemyState.Dying, sm.CurrentState);
            Assert.IsFalse(sm.IsAlive);
            Assert.IsFalse(sm.CanMove);

            // All 5 triggers must return false and state remains Dying
            Assert.IsFalse(sm.StartDescent());
            Assert.IsFalse(sm.Lock());
            Assert.IsFalse(sm.Unlock());
            Assert.IsFalse(sm.ReachBase());
            Assert.IsFalse(sm.Die());

            Assert.AreEqual(EnemyState.Dying, sm.CurrentState);
        }

        [Test]
        public void TerminalState_ReachedBase_IgnoresAllTriggers_NeverTransitionsToDying()
        {
            var sm = new EnemyStateMachine();
            sm.StartDescent();
            sm.ReachBase();

            Assert.AreEqual(EnemyState.ReachedBase, sm.CurrentState);
            Assert.IsFalse(sm.IsAlive);
            Assert.IsFalse(sm.CanMove);

            // All 5 triggers must return false and state remains ReachedBase
            Assert.IsFalse(sm.StartDescent());
            Assert.IsFalse(sm.Lock());
            Assert.IsFalse(sm.Unlock());
            Assert.IsFalse(sm.Die());
            Assert.IsFalse(sm.ReachBase());

            Assert.AreEqual(EnemyState.ReachedBase, sm.CurrentState);
        }
    }
}
