namespace Foundation
{
    public struct DamageDealtEvent
    {
        public readonly bool TargetIsPlayer;
        public readonly bool IsHazard;
        public readonly int BaseDamage;
        public readonly int FinalDamage;
        public readonly ElementType AttackerElement;
        public readonly Effectiveness Effectiveness;

        public DamageDealtEvent(
            bool targetIsPlayer,
            bool isHazard,
            int baseDamage,
            int finalDamage,
            ElementType attackerElement,
            Effectiveness effectiveness)
        {
            TargetIsPlayer = targetIsPlayer;
            IsHazard = isHazard;
            BaseDamage = baseDamage;
            FinalDamage = finalDamage;
            AttackerElement = attackerElement;
            Effectiveness = effectiveness;
        }
    }
}