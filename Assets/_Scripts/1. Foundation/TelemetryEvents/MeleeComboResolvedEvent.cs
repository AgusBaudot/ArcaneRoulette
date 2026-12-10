namespace Foundation
{
    public readonly struct MeleeComboResolvedEvent
    {
        public readonly int EnemyId;
        public readonly bool HitPlayer;

        public MeleeComboResolvedEvent(int enemyId, bool hitPlayer)
        {
            EnemyId = enemyId;
            HitPlayer = hitPlayer;
        }
    }
}