namespace Foundation
{
    public readonly struct EnemyActivatedEvent
    {
        public readonly int EnemyId;
        public readonly string EnemyType;

        public EnemyActivatedEvent(int enemyId, string enemyType)
        {
            EnemyId = enemyId;
            EnemyType = enemyType;
        }
    }
}