namespace Foundation
{
    public readonly struct BruteChargeResolvedEvent
    {
        public readonly int EnemyId;
        public readonly bool HitPlayer;
        public readonly bool BlockedByShield;
        public readonly bool HitObstacle;

        public BruteChargeResolvedEvent(int enemyId, bool hitPlayer, bool blockedByShield, bool hitObstacle)
        {
            EnemyId = enemyId;
            HitPlayer = hitPlayer;
            BlockedByShield = blockedByShield;
            HitObstacle = hitObstacle;
        }
    }
}