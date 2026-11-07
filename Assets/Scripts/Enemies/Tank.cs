namespace TypeStrike.Enemies
{
    /// <summary>
    /// Tank enemy ship: heavy armored assault ship.
    /// Base damage: 2, Score bonus: 150 per AGENTS.md.
    /// </summary>
    public class Tank : EnemyShip
    {
        public const int DefaultBaseDamage = 2;
        public const int DefaultScoreValue = 150;

        public override int BaseDamage => DefaultBaseDamage;
        public override int ScoreValue => DefaultScoreValue;
    }
}
