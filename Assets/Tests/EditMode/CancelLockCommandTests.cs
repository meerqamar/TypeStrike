using NUnit.Framework;
using TypeStrike.Input;

namespace TypeStrike.Tests
{
    public class CancelLockCommandTests
    {
        private class FakeTypingTarget : ITypingTarget
        {
            public int CancelCallCount { get; private set; }

            public void HandleLetter(char c)
            {
            }

            public void HandleCancel()
            {
                CancelCallCount++;
            }
        }

        [Test]
        public void Execute_CallsHandleCancel_ExactlyOnce()
        {
            var target = new FakeTypingTarget();
            var command = new CancelLockCommand(target);

            command.Execute();

            Assert.AreEqual(1, target.CancelCallCount);
        }

        [Test]
        public void Execute_WithNullTarget_DoesNotThrow()
        {
            var command = new CancelLockCommand(null);
            Assert.DoesNotThrow(() => command.Execute());
        }
    }
}

