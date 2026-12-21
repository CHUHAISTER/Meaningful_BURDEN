using System;

public sealed class WashRun
{
    public const int ShiftsPerPeriod = 4;
    // Cumulative payments due every four shifts.
    private static readonly decimal[] Targets =
        { 10m, 35m, 75m, 150m, 400m, 800m, 2000m, 5000m, 15000m, 45000m, 100000m, 200000m };
    public static int ShiftCount => ShiftsPerPeriod * Targets.Length;
    public static decimal FinalTarget => Targets[Targets.Length - 1];

    private readonly WashUpgrades upgrades;
    private bool shiftActive;
    private int period;

    public WashRun(WashUpgrades upgrades)
    {
        this.upgrades = upgrades;
    }

    public int CompletedShifts { get; private set; }
    public int DueDay => (period + 1) * ShiftsPerPeriod;
    public decimal Target => Targets[period];
    public decimal? NextTarget => period + 1 < Targets.Length ? Targets[period + 1] : (decimal?)null;
    public decimal Paid { get; private set; }
    public decimal Outstanding => Target - Paid;
    public decimal Balance { get; private set; }
    public bool PaymentRequired => CompletedShifts == DueDay && Outstanding > 0m;
    public bool MissedPayment => PaymentRequired && Balance < Outstanding;
    public bool Won => CompletedShifts == ShiftCount && Paid == FinalTarget;
    public bool Finished => MissedPayment || Won;
    public bool CanUpgrade => !shiftActive && !Finished && !PaymentRequired;
    public decimal PaymentAmount => shiftActive || Finished ? 0m : Math.Min(Balance, Outstanding);

    public bool TryStartShift()
    {
        if (shiftActive || Finished || PaymentRequired)
            return false;

        if (CompletedShifts == DueDay)
            period++;
        shiftActive = true;
        return true;
    }

    public void FinishShift(decimal earnings)
    {
        if (!shiftActive)
            return;

        shiftActive = false;
        Balance += earnings;
        CompletedShifts++;
    }

    public bool TryPayDebt()
    {
        decimal amount = PaymentAmount;
        if (amount <= 0m)
            return false;

        Balance -= amount;
        Paid += amount;
        return true;
    }

    public bool TryBuyUpgrade(UpgradeType type)
    {
        decimal available = Balance;
        if (!CanUpgrade || !upgrades.TryBuy(type, ref available))
            return false;

        Balance = available;
        return true;
    }
}
