namespace TypeStrike.Enemies
{
    /// <summary>
    /// Scout enemy ship: standard fast recon ship.
    /// Base damage: 1, Score bonus: 50.
    /// </summary>
    public class Scout : EnemyShip
    {
        public const int DefaultBaseDamage = 1;
        public const int DefaultScoreValue = 50;

        public override int BaseDamage => DefaultBaseDamage;
        public override int ScoreValue => DefaultScoreValue;
    }
}
