using System;

public sealed class WashRound
{
    public const int DurationSeconds = 10;
    public const decimal DefaultDollarsPerPlate = 0.01m;
    public const decimal DefaultGoldenMultiplier = 100m;
    public const decimal DefaultDollarsPerGoldenPlate = DefaultDollarsPerPlate * DefaultGoldenMultiplier;

    private readonly double deadline;
    private bool awaitingPlate;

    public decimal DollarsPerPlate { get; }
    public decimal DollarsPerGoldenPlate { get; }

    public int RegularPlates { get; private set; }
    public int GoldenPlates { get; private set; }
    public int Plates => RegularPlates + GoldenPlates;
    public decimal RegularEarnings => RegularPlates * DollarsPerPlate;
    public decimal GoldenEarnings => GoldenPlates * DollarsPerGoldenPlate;
    public decimal EarningsInDollars => RegularEarnings + GoldenEarnings;
    public decimal LastPayment { get; private set; }

    public WashRound(double startTime)
        : this(startTime, DefaultDollarsPerPlate, DefaultGoldenMultiplier, DurationSeconds)
    {
    }

    public WashRound(double startTime, decimal dollarsPerPlate, decimal goldenMultiplier, double durationSeconds)
    {
        DollarsPerPlate = Math.Max(0m, Math.Round(dollarsPerPlate, 2, MidpointRounding.AwayFromZero));
        decimal multiplier = Math.Max(1m, goldenMultiplier);
        DollarsPerGoldenPlate = Math.Round(DollarsPerPlate * multiplier, 2, MidpointRounding.AwayFromZero);
        deadline = startTime + Math.Max(1.0, durationSeconds);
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