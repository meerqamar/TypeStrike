using System.Collections.Generic;
using NUnit.Framework;
using TypeStrike.Input;

namespace TypeStrike.Tests
{
    public class TypeLetterCommandTests
    {
        private class FakeTypingTarget : ITypingTarget
        {
            public List<char> HandledLetters { get; } = new List<char>();
            public int CancelCount { get; private set; }

            public void HandleLetter(char c) => HandledLetters.Add(c);
            public void HandleCancel() => CancelCount++;
        }

        [Test]
        public void Execute_CallsHandleLetter_WithExactChar()
        {
            var target = new FakeTypingTarget();
            var command = new TypeLetterCommand(target, 'k');

            command.Execute();

            Assert.AreEqual(1, target.HandledLetters.Count);
            Assert.AreEqual('k', target.HandledLetters[0]);
        }

        [Test]
        public void Execute_PreservesLetterCase()
        {
            var target = new FakeTypingTarget();
            var command = new TypeLetterCommand(target, 'R');

            command.Execute();

            Assert.AreEqual(1, target.HandledLetters.Count);
            Assert.AreEqual('R', target.HandledLetters[0]);
        }

        [Test]
        public void Execute_WithNullTarget_DoesNotThrow()
        {
            var command = new TypeLetterCommand(null, 'a');
            Assert.DoesNotThrow(() => command.Execute());
        }
    }
}

