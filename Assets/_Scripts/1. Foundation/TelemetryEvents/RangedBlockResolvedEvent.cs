namespace Foundation
{
    public readonly struct RangedBlockResolvedEvent
    {
        public readonly int EnemyId;
        public readonly int ProjectilesBlocked;
        public readonly bool BlockedAny;

        public RangedBlockResolvedEvent(int enemyId, int projectilesBlocked, bool blockedAny)
        {
            EnemyId = enemyId;
            ProjectilesBlocked = projectilesBlocked;
            BlockedAny = blockedAny;
        }
    }
}