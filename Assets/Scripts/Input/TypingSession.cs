using System;

namespace TypeStrike.Input
{
    /// <summary>
    /// Result of attempting to type a letter against a TypingSession.
    /// </summary>
    public enum TypingResult
    {
        Correct,
        Typo,
        Completed
    }

    /// <summary>
    /// Plain C# class (no Unity types) representing the typing progress on a single word.
    /// Manages letter matching, progress tracking, cancellation, and completion detection.
    /// Pure logic ensures fast, deterministic EditMode unit testing.
    /// </summary>
    public class TypingSession
    {
        public string Word { get; private set; }
        public int TypedCount { get; private set; }

        public int RemainingCount => string.IsNullOrEmpty(Word) ? 0 : Word.Length - TypedCount;
        public bool IsComplete => !string.IsNullOrEmpty(Word) && TypedCount >= Word.Length;

        public TypingSession(string word)
        {
            Reset(word);
        }

        /// <summary>
        /// Sets a new target word (trimmed and lowercased) and resets typing progress to zero.
        /// Throws ArgumentException if word is null or consists only of whitespace.
        /// </summary>
        public void Reset(string word)
        {
            if (word == null || word.Trim().Length == 0)
                throw new ArgumentException("Target word cannot be null, empty, or whitespace.", nameof(word));

            Word = word.Trim().ToLowerInvariant();
            TypedCount = 0;
        }

        /// <summary>
        /// Resets typing progress back to 0 without changing the target word.
        /// Used by CancelLockCommand when the player cancels lock-on.
        /// </summary>
        public void Cancel()
        {
            TypedCount = 0;
        }

        /// <summary>
        /// Evaluates a typed character against the next expected character in Word.
        /// Case-insensitive matching.
        /// </summary>
        public TypingResult TypeLetter(char c)
        {
            if (IsComplete)
                return TypingResult.Completed;

            char normalizedInput = char.ToLowerInvariant(c);

            if (normalizedInput == Word[TypedCount])
            {
                TypedCount++;
                return IsComplete ? TypingResult.Completed : TypingResult.Correct;
            }

            return TypingResult.Typo;
        }
    }
}
