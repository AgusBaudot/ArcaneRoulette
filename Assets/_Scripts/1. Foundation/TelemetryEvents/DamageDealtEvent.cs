namespace Foundation
{
    public struct DamageDealtEvent
    {
        public readonly bool TargetIsPlayer;
        public readonly int BaseDamage;
        public readonly int FinalDamage;
        public readonly ElementType AttackerElement;
        public readonly Effectiveness Effectiveness;

        public DamageDealtEvent(
            bool targetIsPlayer,
            int baseDamage,
            int finalDamage,
            ElementType attackerElement,
            Effectiveness effectiveness)
        {
            TargetIsPlayer = targetIsPlayer;
            BaseDamage = baseDamage;
            FinalDamage = finalDamage;
            AttackerElement = attackerElement;
            Effectiveness = effectiveness;
        }
    }
}