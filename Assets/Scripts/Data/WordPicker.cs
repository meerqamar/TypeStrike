using System;
using System.Collections.Generic;
using System.Linq;

namespace TypeStrike.Data
{
    /// <summary>
    /// Plain C# class responsible for selecting words from a collection while
    /// enforcing length constraints, first-letter exclusions, and maintaining
    /// a rolling history to avoid repeating recent words.
    /// Keeping this separate from WordBank (ScriptableObject) prevents runtime state
    /// mutation and makes EditMode unit tests clean and isolated.
    /// </summary>
    public class WordPicker
    {
        public const int DefaultHistoryCapacity = 10;

        private readonly List<string> _words;
        private readonly Queue<string> _recentWords;
        private readonly int _historyCapacity;
        private readonly Random _random;

        public IReadOnlyCollection<string> RecentWords => _recentWords;
        public int HistoryCapacity => _historyCapacity;

        public WordPicker(IEnumerable<string> words, int historyCapacity = DefaultHistoryCapacity, Random random = null)
        {
            if (words == null)
                throw new ArgumentNullException(nameof(words));

            _words = words
                .Where(w => !string.IsNullOrWhiteSpace(w))
                .Select(w => w.Trim().ToLowerInvariant())
                .Distinct()
                .ToList();

            _historyCapacity = Math.Max(0, historyCapacity);
            _recentWords = new Queue<string>(_historyCapacity);
            _random = random ?? new Random();
        }

        /// <summary>
        /// Clears the recent word history. Useful when restarting a wave or resetting test conditions.
        /// </summary>
        public void ClearHistory()
        {
            _recentWords.Clear();
        }

        /// <summary>
        /// Selects a word meeting min/max length and not starting with any of the excluded letters.
        /// Avoids words present in the recent history window.
        /// </summary>
        public string GetWord(int minLen, int maxLen, IEnumerable<char> excludedFirstLetters = null)
        {
            HashSet<char> excludedSet = null;
            if (excludedFirstLetters != null)
            {
                excludedSet = new HashSet<char>(excludedFirstLetters.Select(char.ToLowerInvariant));
            }

            // Step 1: Filter by length and excluded initial letters
            var eligible = _words.Where(w =>
                w.Length >= minLen &&
                w.Length <= maxLen &&
                (excludedSet == null || !excludedSet.Contains(w[0]))
            ).ToList();

            if (eligible.Count == 0)
                return null;

            // Step 2: Filter out words in recent history
            var candidates = eligible.Where(w => !_recentWords.Contains(w)).ToList();

            // Fallback: if all eligible words are in recent history (e.g. pool size <= history window),
            // relax history constraint rather than returning null.
            if (candidates.Count == 0)
            {
                candidates = eligible;
            }

            int index = _random.Next(candidates.Count);
            string chosen = candidates[index];

            // Step 3: Record into recent history
            RecordWord(chosen);

            return chosen;
        }

        private void RecordWord(string word)
        {
            if (_historyCapacity <= 0)
                return;

            _recentWords.Enqueue(word);
            while (_recentWords.Count > _historyCapacity)
            {
                _recentWords.Dequeue();
            }
        }
    }
}

