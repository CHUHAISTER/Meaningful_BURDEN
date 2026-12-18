using System;

public sealed class WashRound
{
    public const int DurationSeconds = 60;
    public const decimal DollarsPerPlate = 0.01m;

    private readonly double deadline;
    private bool awaitingPlate;

    public int Plates { get; private set; }
    public decimal EarningsInDollars => Plates * DollarsPerPlate;

    public WashRound(double startTime)
    {
        deadline = startTime + DurationSeconds;
    }

    public double Remaining(double now) => Math.Max(0, deadline - now);

    public bool TryCompletePlate(double now)
    {
        if (awaitingPlate || now >= deadline)
            return false;

        Plates++;
        awaitingPlate = true;
        return true;
    }

    public void BeginNextPlate() => awaitingPlate = false;
}
