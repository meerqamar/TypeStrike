using NUnit.Framework;
using TypeStrike.Core;

namespace TypeStrike.Tests.EditMode
{
    [TestFixture]
    public class GameFlowStateMachineTests
    {
        [Test]
        public void InitialState_IsMenu()
        {
            var sm = new GameFlowStateMachine();
            Assert.AreEqual(GameFlowState.Menu, sm.CurrentState);
        }

        [Test]
        public void Menu_StartGame_TransitionsToPlaying()
        {
            var sm = new GameFlowStateMachine(GameFlowState.Menu);
            bool result = sm.StartGame();

            Assert.IsTrue(result);
            Assert.AreEqual(GameFlowState.Playing, sm.CurrentState);
        }

        [Test]
        public void Menu_IgnoredTriggers_ReturnFalse_AndStateRemainsMenu()
        {
            var sm = new GameFlowStateMachine(GameFlowState.Menu);

            Assert.IsFalse(sm.Pause());
            Assert.IsFalse(sm.Resume());
            Assert.IsFalse(sm.WaveCleared(true));
            Assert.IsFalse(sm.BreakFinished());
            Assert.IsFalse(sm.HullDepleted());
            Assert.IsFalse(sm.Restart());
            Assert.IsFalse(sm.GameWon());

            Assert.AreEqual(GameFlowState.Menu, sm.CurrentState);
        }

        [Test]
        public void Playing_WaveCleared_WithWavesRemaining_TransitionsToWaveBreak()
        {
            var sm = new GameFlowStateMachine(GameFlowState.Playing);
            bool result = sm.WaveCleared(wavesRemain: true);

            Assert.IsTrue(result);
            Assert.AreEqual(GameFlowState.WaveBreak, sm.CurrentState);
        }

        [Test]
        public void Playing_WaveCleared_NoWavesRemaining_ReturnsFalse_AndStaysPlaying()
        {
            var sm = new GameFlowStateMachine(GameFlowState.Playing);
            bool result = sm.WaveCleared(wavesRemain: false);

            Assert.IsFalse(result);
            Assert.AreEqual(GameFlowState.Playing, sm.CurrentState);
        }

        [Test]
        public void Playing_Pause_TransitionsToPaused()
        {
            var sm = new GameFlowStateMachine(GameFlowState.Playing);
            bool result = sm.Pause();

            Assert.IsTrue(result);
            Assert.AreEqual(GameFlowState.Paused, sm.CurrentState);
        }

        [Test]
        public void Playing_HullDepleted_TransitionsToGameOver()
        {
            var sm = new GameFlowStateMachine(GameFlowState.Playing);
            bool result = sm.HullDepleted();

            Assert.IsTrue(result);
            Assert.AreEqual(GameFlowState.GameOver, sm.CurrentState);
        }

        [Test]
        public void Playing_GameWon_TransitionsToWon()
        {
            var sm = new GameFlowStateMachine(GameFlowState.Playing);
            bool result = sm.GameWon();

            Assert.IsTrue(result);
            Assert.AreEqual(GameFlowState.Won, sm.CurrentState);
        }

        [Test]
        public void Playing_IgnoredTriggers_ReturnFalse_AndStateRemainsPlaying()
        {
            var sm = new GameFlowStateMachine(GameFlowState.Playing);

            Assert.IsFalse(sm.StartGame());
            Assert.IsFalse(sm.Resume());
            Assert.IsFalse(sm.BreakFinished());
            Assert.IsFalse(sm.Restart());

            Assert.AreEqual(GameFlowState.Playing, sm.CurrentState);
        }

        [Test]
        public void WaveBreak_BreakFinished_TransitionsToPlaying()
        {
            var sm = new GameFlowStateMachine(GameFlowState.WaveBreak);
            bool result = sm.BreakFinished();

            Assert.IsTrue(result);
            Assert.AreEqual(GameFlowState.Playing, sm.CurrentState);
        }

        [Test]
        public void WaveBreak_HullDepleted_TransitionsToGameOver()
        {
            var sm = new GameFlowStateMachine(GameFlowState.WaveBreak);
            bool result = sm.HullDepleted();

            Assert.IsTrue(result);
            Assert.AreEqual(GameFlowState.GameOver, sm.CurrentState);
        }

        [Test]
        public void WaveBreak_IgnoredTriggers_ReturnFalse_AndStateRemainsWaveBreak()
        {
            var sm = new GameFlowStateMachine(GameFlowState.WaveBreak);

            Assert.IsFalse(sm.StartGame());
            Assert.IsFalse(sm.Pause());
            Assert.IsFalse(sm.Resume());
            Assert.IsFalse(sm.WaveCleared(true));
            Assert.IsFalse(sm.Restart());
            Assert.IsFalse(sm.GameWon());

            Assert.AreEqual(GameFlowState.WaveBreak, sm.CurrentState);
        }

        [Test]
        public void Paused_Resume_TransitionsToPlaying()
        {
            var sm = new GameFlowStateMachine(GameFlowState.Paused);
            bool result = sm.Resume();

            Assert.IsTrue(result);
            Assert.AreEqual(GameFlowState.Playing, sm.CurrentState);
        }

        [Test]
        public void Paused_HullDepleted_TransitionsToGameOver()
        {
            // Lethal damage arriving right before pause resolves to GameOver
            var sm = new GameFlowStateMachine(GameFlowState.Paused);
            bool result = sm.HullDepleted();

            Assert.IsTrue(result);
            Assert.AreEqual(GameFlowState.GameOver, sm.CurrentState);
        }

        [Test]
        public void Paused_IgnoredTriggers_ReturnFalse_AndStateRemainsPaused()
        {
            var sm = new GameFlowStateMachine(GameFlowState.Paused);

            Assert.IsFalse(sm.StartGame());
            Assert.IsFalse(sm.Pause());
            Assert.IsFalse(sm.WaveCleared(true));
            Assert.IsFalse(sm.BreakFinished());
            Assert.IsFalse(sm.Restart());
            Assert.IsFalse(sm.GameWon());

            Assert.AreEqual(GameFlowState.Paused, sm.CurrentState);
        }

        [Test]
        public void GameOver_Restart_TransitionsToPlaying()
        {
            var sm = new GameFlowStateMachine(GameFlowState.GameOver);
            bool result = sm.Restart();

            Assert.IsTrue(result);
            Assert.AreEqual(GameFlowState.Playing, sm.CurrentState);
        }

        [Test]
        public void GameOver_IgnoredTriggers_ReturnFalse_AndStateRemainsGameOver()
        {
            var sm = new GameFlowStateMachine(GameFlowState.GameOver);

            Assert.IsFalse(sm.StartGame());
            Assert.IsFalse(sm.Pause());
            Assert.IsFalse(sm.Resume());
            Assert.IsFalse(sm.WaveCleared(true));
            Assert.IsFalse(sm.BreakFinished());
            Assert.IsFalse(sm.HullDepleted());
            Assert.IsFalse(sm.GameWon());

            Assert.AreEqual(GameFlowState.GameOver, sm.CurrentState);
        }

        [Test]
        public void Won_Restart_TransitionsToPlaying()
        {
            var sm = new GameFlowStateMachine(GameFlowState.Won);
            bool result = sm.Restart();

            Assert.IsTrue(result);
            Assert.AreEqual(GameFlowState.Playing, sm.CurrentState);
        }

        [Test]
        public void Won_IgnoredTriggers_ReturnFalse_AndStateRemainsWon()
        {
            var sm = new GameFlowStateMachine(GameFlowState.Won);

            Assert.IsFalse(sm.StartGame());
            Assert.IsFalse(sm.Pause());
            Assert.IsFalse(sm.Resume());
            Assert.IsFalse(sm.WaveCleared(true));
            Assert.IsFalse(sm.BreakFinished());
            Assert.IsFalse(sm.HullDepleted());
            Assert.IsFalse(sm.GameWon());

            Assert.AreEqual(GameFlowState.Won, sm.CurrentState);
        }

        [Test]
        public void Restart_FromGameOver_ResetsHullTrackerToEight()
        {
            var hull = new HullTracker();
            var sm = new GameFlowStateMachine(hull, GameFlowState.Playing);

            // Deplete hull and transition to GameOver
            hull.TakeDamage(8);
            Assert.IsTrue(hull.IsDepleted);
            sm.HullDepleted();
            Assert.AreEqual(GameFlowState.GameOver, sm.CurrentState);

            // Coordinated Restart: transitions state to Playing and automatically resets hull to 8
            bool restarted = sm.Restart();

            Assert.IsTrue(restarted);
            Assert.AreEqual(GameFlowState.Playing, sm.CurrentState);
            Assert.AreEqual(8, hull.CurrentHull);
            Assert.IsFalse(hull.IsDepleted);
        }
    }
}
