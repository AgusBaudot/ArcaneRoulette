namespace Foundation
{
    public readonly struct HealerHealTickEvent
    {
        public readonly int HealerId;
        public readonly int TargetId;
        public readonly float AttemptedHeal;
        public readonly float ActualHeal;

        public HealerHealTickEvent(int healerId, int targetId, float attemptedHeal, float actualHeal)
        {
            HealerId = healerId;
            TargetId = targetId;
            AttemptedHeal = attemptedHeal;
            ActualHeal = actualHeal;
        }
    }
}