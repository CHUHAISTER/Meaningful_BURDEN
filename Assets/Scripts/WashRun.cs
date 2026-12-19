public sealed class WashRun
{
    public const int ShiftCount = 7;
    public const decimal Debt = 150m;

    public int CompletedShifts { get; private set; }
    public int DaysLeft => ShiftCount - CompletedShifts;
    public decimal Balance { get; private set; }
    public bool Finished => DaysLeft == 0;
    public bool DebtCovered => Balance >= Debt;
    public bool TrySpend(decimal amount)
    {
        if (amount < 0m || Balance < amount)
            return false;

        Balance -= amount;
        return true;
    }
    public void FinishShift(decimal earnings)
    {
        if (Finished)
            return;

        Balance += earnings;
        CompletedShifts++;
    }
}
