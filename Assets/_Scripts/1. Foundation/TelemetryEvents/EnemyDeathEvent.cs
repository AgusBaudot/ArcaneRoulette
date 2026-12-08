namespace Foundation
{
    public readonly struct EnemyDeathEvent
    {
        public readonly int EnemyId;
        public readonly string EnemyType;

        public EnemyDeathEvent(int enemyId, string enemyType)
        {
            EnemyId = enemyId;
            EnemyType = enemyType;
        }
    }
}