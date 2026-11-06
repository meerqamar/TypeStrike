namespace TypeStrike.Logic
{
    /// <summary>
    /// All Boolean rules of TypeStrike as pure functions (no Unity types, no state).
    /// Each rule has a simplified form (used by the game) and an original form
    /// (used only by tests to prove the De Morgan rewrite is correct).
    /// </summary>
    public static class RuleEvaluator
    {
        // Rule 1: shielded ship can be damaged unless shield is up AND player is not charged.
        // NOT(S AND NOT C) == NOT S OR C
        public static bool Vulnerable(bool shieldUp, bool charged) => !shieldUp || charged;
        public static bool VulnerableOriginal(bool shieldUp, bool charged) => !(shieldUp && !charged);

        // Rule 2: spawning allowed when screen is not full and no boss is active.
        // NOT(F OR B) == NOT F AND NOT B
        public static bool SpawnAllowed(bool screenFull, bool bossActive) => !screenFull && !bossActive;
        public static bool SpawnAllowedOriginal(bool screenFull, bool bossActive) => !(screenFull || bossActive);

        // Rule 3: no friendly-fire penalty unless a word was completed on an ally.
        // NOT(W AND A) == NOT W OR NOT A
        public static bool NoPenalty(bool wordDone, bool targetIsAlly) => !wordDone || !targetIsAlly;
        public static bool NoPenaltyOriginal(bool wordDone, bool targetIsAlly) => !(wordDone && targetIsAlly);

        // Boss phase 2: exposed when at least one generator is down.
        // NOT(S1 AND S2) == NOT S1 OR NOT S2
        public static bool BossExposedPhase2(bool s1Up, bool s2Up) => !s1Up || !s2Up;
        public static bool BossExposedPhase2Original(bool s1Up, bool s2Up) => !(s1Up && s2Up);

        // Boss phase 3 (stretch goal): exposed only when both generators are down.
        // NOT(S1 OR S2) == NOT S1 AND NOT S2
        public static bool BossExposedPhase3(bool s1Up, bool s2Up) => !s1Up && !s2Up;
        public static bool BossExposedPhase3Original(bool s1Up, bool s2Up) => !(s1Up || s2Up);

        // Lock-on: a ship can be locked when alive, on screen and its first letter matches.
        public static bool Eligible(bool alive, bool onScreen, bool firstLetterMatches) => alive && onScreen && firstLetterMatches;
        // NOT Eligible == NOT L OR NOT V OR NOT M
        public static bool NotEligible(bool alive, bool onScreen, bool firstLetterMatches) => !alive || !onScreen || !firstLetterMatches;
    }
}
