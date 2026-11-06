using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TypeStrike.Data
{
    /// <summary>
    /// ScriptableObject storing word tiers (short, medium, long) for TypeStrike.
    /// Acts as immutable configuration data; active selection state and history tracking
    /// are delegated to WordPicker to prevent runtime state mutation and enable clean testing.
    /// </summary>
    [CreateAssetMenu(fileName = "WordBank", menuName = "TypeStrike/WordBank")]
    public class WordBank : ScriptableObject
    {
        [Header("Tiers (60 lowercase words each)")]
        [SerializeField] private string[] shortWords = new string[]
        {
            "ace", "act", "aim", "arm", "bat", "bay", "bow", "cup", "dot", "eye",
            "fit", "fly", "fog", "fox", "gap", "gun", "hit", "hop", "ice", "ion",
            "jam", "jaw", "joy", "key", "kit", "lap", "log", "map", "net", "oak",
            "orb", "owl", "pen", "pin", "ray", "rib", "rim", "rod", "row", "run",
            "sea", "sky", "spy", "sun", "tag", "tip", "top", "van", "war", "web",
            "beam", "bolt", "claw", "core", "dart", "echo", "fire", "glow", "grid", "iron"
        };

        [SerializeField] private string[] mediumWords = new string[]
        {
            "blade", "blast", "brass", "brave", "cloak", "cloud", "comet", "crash", "drift", "eagle",
            "flame", "flare", "flash", "frost", "ghost", "giant", "guard", "laser", "light", "lunar",
            "magic", "nomad", "orbit", "phase", "pulse", "radar", "rover", "scale", "solar", "spark",
            "spear", "storm", "trail", "vapor", "viper",
            "anchor", "beacon", "bronze", "canyon", "crater", "falcon", "galaxy", "meteor", "nebula", "planet",
            "pulsar", "rocket", "shadow", "shield", "strike", "target", "tundra", "vector", "vortex",
            "carrier", "cruiser", "eclipse", "fighter", "gravity", "quantum"
        };

        [SerializeField] private string[] longWords = new string[]
        {
            "asteroid", "blizzard", "defender", "explorer", "fortress", "guardian", "hyperion",
            "intercept", "overload", "sentinel", "starship", "vanguard", "velocity", "corridor",
            "aftermath", "commander", "generator", "supernova", "satellite", "signature", "viewpoint",
            "blackout", "centurion", "destroyer", "firewall", "frequency", "lightning", "monolith", "navigator",
            "aerospace", "countdown", "frontline", "nightfall", "paramount", "perimeter", "relentless", "resistance",
            "atmosphere", "battleship", "checkpoint", "cybernetic", "horsepower", "hypersonic",
            "interlock", "juggernaut", "leviathan", "mastermind", "navigation", "overdrive", "powerhouse", "propulsion",
            "spacecraft", "teleporter", "underworld", "wavelength", "windstorm", "witchcraft",
            "disruptor", "hemisphere", "earthquake"
        };

        // Non-serialized runtime session for convenience access without dirtying the ScriptableObject asset
        [NonSerialized] private WordPicker _defaultPicker;

        public IReadOnlyList<string> ShortWords => shortWords;
        public IReadOnlyList<string> MediumWords => mediumWords;
        public IReadOnlyList<string> LongWords => longWords;

        /// <summary>
        /// Returns all words across short, medium, and long tiers.
        /// </summary>
        public IEnumerable<string> GetAllWords()
        {
            return (shortWords ?? Array.Empty<string>())
                .Concat(mediumWords ?? Array.Empty<string>())
                .Concat(longWords ?? Array.Empty<string>());
        }

        /// <summary>
        /// Factory method to create an independent, plain C# WordPicker session.
        /// Ideal for unit tests, game managers, or separate wave directors.
        /// </summary>
        public WordPicker CreatePicker(int historyCapacity = WordPicker.DefaultHistoryCapacity, System.Random random = null)
        {
            return new WordPicker(GetAllWords(), historyCapacity, random);
        }

        /// <summary>
        /// Retrieves a word using a dedicated WordPicker instance.
        /// </summary>
        public string GetWord(WordPicker picker, int minLen, int maxLen, IEnumerable<char> excludedFirstLetters = null)
        {
            if (picker == null)
                throw new ArgumentNullException(nameof(picker));

            return picker.GetWord(minLen, maxLen, excludedFirstLetters);
        }

        /// <summary>
        /// Convenience method adhering to the Sprint 1.1 signature. Uses a runtime WordPicker instance.
        /// </summary>
        public string GetWord(int minLen, int maxLen, IEnumerable<char> excludedFirstLetters = null)
        {
            _defaultPicker ??= CreatePicker();
            return _defaultPicker.GetWord(minLen, maxLen, excludedFirstLetters);
        }
    }
}
