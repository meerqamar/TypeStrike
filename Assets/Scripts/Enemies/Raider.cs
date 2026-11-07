namespace TypeStrike.Enemies
{
    /// <summary>
    /// Raider enemy ship: fast strike craft.
    /// Base damage: 1, Score bonus: 60 per AGENTS.md.
    /// </summary>
    public class Raider : EnemyShip
    {
        public const int DefaultBaseDamage = 1;
        public const int DefaultScoreValue = 60;

        public override int BaseDamage => DefaultBaseDamage;
        public override int ScoreValue => DefaultScoreValue;
    }
}
