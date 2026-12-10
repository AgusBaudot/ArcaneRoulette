namespace Foundation
{
    public readonly struct EnemyAttackResolvedEvent
    {
        public readonly string EnemyType;
        public readonly bool HitPlayer;

        public EnemyAttackResolvedEvent(string enemyType, bool hitPlayer)
        {
            EnemyType = enemyType;
            HitPlayer = hitPlayer;
        }
    }
}