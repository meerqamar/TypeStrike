using System;
using NUnit.Framework;
using TypeStrike.Input;

namespace TypeStrike.Tests
{
    public class TypingSessionTests
    {
        [Test]
        public void ConstructorAndReset_TrimsAndLowercasesWord()
        {
            var session = new TypingSession("  Scout  ");

            Assert.AreEqual("scout", session.Word, "Word should be trimmed and stored in lowercase.");
            Assert.AreEqual(0, session.TypedCount);
            Assert.AreEqual(5, session.RemainingCount);
            Assert.IsFalse(session.IsComplete);

            session.Reset("   RAIDER   ");
            Assert.AreEqual("raider", session.Word, "Reset should trim and store lowercase.");
            Assert.AreEqual(0, session.TypedCount);
        }

        [Test]
        public void CleanCompletion_LastLetterReturnsCompleted()
        {
            var session = new TypingSession("ace");

            Assert.AreEqual("ace", session.Word);
            Assert.AreEqual(0, session.TypedCount);
            Assert.AreEqual(3, session.RemainingCount);
            Assert.IsFalse(session.IsComplete);

            var r1 = session.TypeLetter('a');
            Assert.AreEqual(TypingResult.Correct, r1);
            Assert.AreEqual(1, session.TypedCount);
            Assert.AreEqual(2, session.RemainingCount);
            Assert.IsFalse(session.IsComplete);

            var r2 = session.TypeLetter('c');
            Assert.AreEqual(TypingResult.Correct, r2);
            Assert.AreEqual(2, session.TypedCount);
            Assert.AreEqual(1, session.RemainingCount);
            Assert.IsFalse(session.IsComplete);

            var r3 = session.TypeLetter('e');
            Assert.AreEqual(TypingResult.Completed, r3);
            Assert.AreEqual(3, session.TypedCount);
            Assert.AreEqual(0, session.RemainingCount);
            Assert.IsTrue(session.IsComplete);
        }

        [Test]
        public void Typo_ReturnsTypoAndDoesNotAdvance()
        {
            var session = new TypingSession("laser");

            var result = session.TypeLetter('x');

            Assert.AreEqual(TypingResult.Typo, result);
            Assert.AreEqual(0, session.TypedCount, "Progress must not advance on typo.");
            Assert.AreEqual(5, session.RemainingCount);
            Assert.IsFalse(session.IsComplete);
        }

        [Test]
        public void CorrectLetterAfterTypo_AdvancesNormally()
        {
            var session = new TypingSession("scout");

            // Typo first
            var typoResult = session.TypeLetter('z');
            Assert.AreEqual(TypingResult.Typo, typoResult);
            Assert.AreEqual(0, session.TypedCount);

            // Correct letter afterwards
            var correctResult = session.TypeLetter('s');
            Assert.AreEqual(TypingResult.Correct, correctResult);
            Assert.AreEqual(1, session.TypedCount);
            Assert.AreEqual(4, session.RemainingCount);

            // Next letter
            var secondResult = session.TypeLetter('c');
            Assert.AreEqual(TypingResult.Correct, secondResult);
            Assert.AreEqual(2, session.TypedCount);
        }

        [Test]
        public void UppercaseInput_CountsAsCorrect()
        {
            var session = new TypingSession("scout");

            Assert.AreEqual(TypingResult.Correct, session.TypeLetter('S'));
            Assert.AreEqual(TypingResult.Correct, session.TypeLetter('C'));
            Assert.AreEqual(TypingResult.Correct, session.TypeLetter('O'));
            Assert.AreEqual(TypingResult.Correct, session.TypeLetter('U'));
            Assert.AreEqual(TypingResult.Completed, session.TypeLetter('T'));

            Assert.AreEqual(5, session.TypedCount);
            Assert.IsTrue(session.IsComplete);
        }

        [Test]
        public void Cancel_ResetsProgressToZero_WordRemainsUnchanged()
        {
            var session = new TypingSession("raider");

            session.TypeLetter('r');
            session.TypeLetter('a');
            session.TypeLetter('i');
            Assert.AreEqual(3, session.TypedCount);
            Assert.AreEqual(3, session.RemainingCount);

            session.Cancel();

            Assert.AreEqual(0, session.TypedCount, "Cancel must reset progress to 0.");
            Assert.AreEqual(6, session.RemainingCount);
            Assert.IsFalse(session.IsComplete);
            Assert.AreEqual("raider", session.Word, "Word must remain unchanged after Cancel().");

            // Should be able to type from start again
            Assert.AreEqual(TypingResult.Correct, session.TypeLetter('r'));
            Assert.AreEqual(1, session.TypedCount);
        }

        [Test]
        public void CallsAfterCompletion_ChangeNothingAndReturnCompleted()
        {
            var session = new TypingSession("ion");

            session.TypeLetter('i');
            session.TypeLetter('o');
            var completed = session.TypeLetter('n');
            Assert.AreEqual(TypingResult.Completed, completed);
            Assert.IsTrue(session.IsComplete);
            Assert.AreEqual(3, session.TypedCount);
            Assert.AreEqual(0, session.RemainingCount);

            // Subsequent calls
            var extra1 = session.TypeLetter('x');
            Assert.AreEqual(TypingResult.Completed, extra1);
            Assert.AreEqual(3, session.TypedCount, "TypedCount must not change after completion.");
            Assert.AreEqual(0, session.RemainingCount);

            var extra2 = session.TypeLetter('i');
            Assert.AreEqual(TypingResult.Completed, extra2);
            Assert.AreEqual(3, session.TypedCount);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void EmptyWord_ThrowsArgumentException(string invalidWord)
        {
            Assert.Throws<ArgumentException>(() => new TypingSession(invalidWord));

            var session = new TypingSession("valid");
            Assert.Throws<ArgumentException>(() => session.Reset(invalidWord));
        }
    }
}
