using NUnit.Framework;
using TypeStrike.Input;

namespace TypeStrike.Tests
{
    public class InputHandlerTests
    {
        private class SpyCommand : IGameCommand
        {
            public int ExecuteCount { get; private set; }

            public void Execute()
            {
                ExecuteCount++;
            }
        }

        [Test]
        public void ExecuteCommand_WithNull_DoesNothingAndDoesNotThrow()
        {
            var handler = new InputHandler();
            Assert.DoesNotThrow(() => handler.ExecuteCommand(null));
        }

        [Test]
        public void ExecuteCommand_RunsTheGivenCommand()
        {
            var handler = new InputHandler();
            var spy = new SpyCommand();

            handler.ExecuteCommand(spy);

            Assert.AreEqual(1, spy.ExecuteCount);
        }

        [Test]
        public void ExecuteCommand_MultipleCommands_ExecutedIndependently()
        {
            var handler = new InputHandler();
            var spy1 = new SpyCommand();
            var spy2 = new SpyCommand();

            handler.ExecuteCommand(spy1);
            handler.ExecuteCommand(spy2);
            handler.ExecuteCommand(spy1);

            Assert.AreEqual(2, spy1.ExecuteCount);
            Assert.AreEqual(1, spy2.ExecuteCount);
        }
    }
}

