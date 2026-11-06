using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using TypeStrike.Data;

namespace TypeStrike.Tests
{
    public class WordBankTests
    {
        private WordBank _wordBank;

        [SetUp]
        public void SetUp()
        {
            _wordBank = ScriptableObject.CreateInstance<WordBank>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_wordBank != null)
            {
                Object.DestroyImmediate(_wordBank);
            }
        }

        [Test]
        public void WordBank_TierCounts_AreExactlySixtyWordsEach()
        {
            Assert.AreEqual(60, _wordBank.ShortWords.Count, "Short tier must have exactly 60 words.");
            Assert.AreEqual(60, _wordBank.MediumWords.Count, "Medium tier must have exactly 60 words.");
            Assert.AreEqual(60, _wordBank.LongWords.Count, "Long tier must have exactly 60 words.");
        }

        [Test]
        public void WordBank_NoDuplicates_AcrossAllTiers()
        {
            var allWords = _wordBank.GetAllWords().ToList();
            var uniqueWords = new HashSet<string>(allWords);

            Assert.AreEqual(180, allWords.Count, "Total word bank count should be 180.");
            Assert.AreEqual(180, uniqueWords.Count, "No duplicate words allowed across tiers.");
        }

        [Test]
        public void WordBank_AllWordsAreLowercase()
        {
            foreach (var word in _wordBank.GetAllWords())
            {
                Assert.AreEqual(word.ToLowerInvariant(), word, $"Word '{word}' must be strictly lowercase.");
            }
        }

        [Test]
        public void WordBank_TierLengths_AreWithinExpectedRanges()
        {
            foreach (var word in _wordBank.ShortWords)
            {
                Assert.IsTrue(word.Length >= 3 && word.Length <= 4, $"Short word '{word}' length {word.Length} not in [3, 4].");
            }

            foreach (var word in _wordBank.MediumWords)
            {
                Assert.IsTrue(word.Length >= 5 && word.Length <= 7, $"Medium word '{word}' length {word.Length} not in [5, 7].");
            }

            foreach (var word in _wordBank.LongWords)
            {
                Assert.IsTrue(word.Length >= 8 && word.Length <= 10, $"Long word '{word}' length {word.Length} not in [8, 10].");
            }
        }

        [Test]
        public void GetWord_RespectsRequestedLengthRange()
        {
            var picker = _wordBank.CreatePicker();

            for (int i = 0; i < 20; i++)
            {
                string shortWord = picker.GetWord(3, 4);
                Assert.IsNotNull(shortWord);
                Assert.IsTrue(shortWord.Length >= 3 && shortWord.Length <= 4);

                string medWord = picker.GetWord(5, 7);
                Assert.IsNotNull(medWord);
                Assert.IsTrue(medWord.Length >= 5 && medWord.Length <= 7);

                string longWord = picker.GetWord(8, 10);
                Assert.IsNotNull(longWord);
                Assert.IsTrue(longWord.Length >= 8 && longWord.Length <= 10);
            }
        }

        [Test]
        public void GetWord_NeverReturnsExcludedFirstLetters()
        {
            var picker = _wordBank.CreatePicker();
            char[] excluded = new char[] { 'a', 'b', 'c', 's', 'm' };

            for (int i = 0; i < 30; i++)
            {
                string word = picker.GetWord(3, 10, excluded);
                Assert.IsNotNull(word);
                char firstChar = char.ToLowerInvariant(word[0]);
                Assert.IsFalse(excluded.Contains(firstChar), $"Word '{word}' starts with excluded letter '{firstChar}'.");
            }
        }

        [Test]
        public void GetWord_NoRepeatsWithinTenCalls()
        {
            // Testing rolling history capacity of 10
            var picker = _wordBank.CreatePicker(historyCapacity: 10);
            var returnedWords = new List<string>();

            for (int i = 0; i < 10; i++)
            {
                string word = picker.GetWord(5, 7);
                Assert.IsNotNull(word);
                Assert.IsFalse(returnedWords.Contains(word), $"Word '{word}' repeated within the first 10 calls at step {i}.");
                returnedWords.Add(word);
            }

            // On the 11th call, the chosen word must not be any of the most recent 10 (which are items 1..10)
            string nextWord = picker.GetWord(5, 7);
            var activeWindow = returnedWords.Skip(1).ToList(); // items 1 through 9
            Assert.IsFalse(activeWindow.Contains(nextWord), $"Next word '{nextWord}' was in the active 10-word history window.");
        }

        [Test]
        public void WordPicker_FallbackWhenEligiblePoolIsExhausted()
        {
            // If pool has only 2 words and history capacity is 10, picker should relax history rather than returning null
            var smallPool = new string[] { "ace", "act" };
            var picker = new WordPicker(smallPool, historyCapacity: 10);

            for (int i = 0; i < 5; i++)
            {
                string word = picker.GetWord(3, 3);
                Assert.IsNotNull(word, "Picker should fall back gracefully when small pool is smaller than history capacity.");
                Assert.IsTrue(word == "ace" || word == "act");
            }
        }
    }
}

