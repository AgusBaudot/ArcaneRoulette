namespace Foundation
{
    public readonly struct CurrencyChangedEvent
    {
        public readonly int Delta;
        public readonly int NewBalance;

        public CurrencyChangedEvent(int delta, int newBalance)
        {
            Delta = delta;
            NewBalance = newBalance;
        }
    }
}