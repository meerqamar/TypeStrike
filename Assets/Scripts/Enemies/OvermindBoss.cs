namespace TypeStrike.Enemies
{
    /// <summary>
    /// Boss flagship encountered in the final confrontation.
    /// Immune to Charge Burst per AGENTS.md.
    /// </summary>
    public class OvermindBoss : EnemyShip
    {
        public const int BossBaseDamage = 3;
        public const int BossScoreValue = 500;

        public override int BaseDamage => BossBaseDamage;
        public override int ScoreValue => BossScoreValue;
    }
}
