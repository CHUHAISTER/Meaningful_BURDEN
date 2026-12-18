using System;

public sealed class WashRound
{
    public const int DurationSeconds = 60;
    public const decimal DollarsPerPlate = 0.01m;
    public const decimal DollarsPerGoldenPlate = DollarsPerPlate * 100;

    private readonly double deadline;
    private bool awaitingPlate;

    public int RegularPlates { get; private set; }
    public int GoldenPlates { get; private set; }
    public int Plates => RegularPlates + GoldenPlates;
    public decimal RegularEarnings => RegularPlates * DollarsPerPlate;
    public decimal GoldenEarnings => GoldenPlates * DollarsPerGoldenPlate;
    public decimal EarningsInDollars => RegularEarnings + GoldenEarnings;
    public decimal LastPayment { get; private set; }

    public WashRound(double startTime)
    {
        deadline = startTime + DurationSeconds;
    }

    public double Remaining(double now) => Math.Max(0, deadline - now);

    public bool TryCompletePlate(double now, bool golden)
    {
        if (awaitingPlate || now >= deadline)
            return false;

        if (golden)
            GoldenPlates++;
        else
            RegularPlates++;
        LastPayment = golden ? DollarsPerGoldenPlate : DollarsPerPlate;
        awaitingPlate = true;
        return true;
    }

    public void BeginNextPlate() => awaitingPlate = false;
}
