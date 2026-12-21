using System;
using System.Collections.Generic;

public sealed class WashRound
{
    public const double AutoWashSeconds = 0.3;
    public const int BatchSize = 10;
    public const decimal DefaultGoldenMultiplier = 5m;

    private readonly Queue<decimal> batches = new Queue<decimal>();
    private readonly decimal[] rates;
    private readonly decimal[] batchPrices;
    private readonly decimal goldenMultiplier;
    private readonly double duration;
    private readonly decimal openingBalance;
    private readonly bool autoOrder;
    private readonly bool autoWash;
    private double washStart;
    private int washedSinceStart;
    private double? deadline;
    private bool awaitingPlate;

    public bool Started => deadline.HasValue;
    public int RemainingPlates { get; private set; }
    public int RegularPlates { get; private set; }
    public int GoldenPlates { get; private set; }
    public int Plates => RegularPlates + GoldenPlates;
    public decimal RegularEarnings { get; private set; }
    public decimal GoldenEarnings { get; private set; }
    public decimal EarningsInDollars => RegularEarnings + GoldenEarnings;
    public decimal OrderCosts { get; private set; }
    public int BatchesOrdered => (RemainingPlates + Plates) / BatchSize;
    public decimal NetEarnings => EarningsInDollars - OrderCosts;
    public decimal Balance => openingBalance + NetEarnings;
    public decimal LastPayment { get; private set; }
    public decimal CurrentRate => batches.Count == 0 ? 0m : batches.Peek();
    public decimal GoldenRate => CurrentRate * goldenMultiplier;

    public WashRound(WashUpgrades upgrades, decimal goldenMultiplier, decimal openingBalance)
    {
        this.openingBalance = openingBalance;
        autoOrder = upgrades.AutoOrder;
        autoWash = upgrades.AutoWash;
        duration = upgrades.ShiftDuration;
        this.goldenMultiplier = Math.Max(1m, goldenMultiplier);
        rates = new decimal[upgrades.GetLevel(UpgradeType.Restaurant)];
        batchPrices = new decimal[rates.Length];
        for (int i = 0; i < rates.Length; i++)
        {
            rates[i] = upgrades.RestaurantRate(i + 1);
            batchPrices[i] = upgrades.BatchPrice(i + 1);
        }
    }

    public double Remaining(double now) => deadline.HasValue ? Math.Max(0, deadline.Value - now) : duration;

    public decimal OrderCost(int restaurant) =>
        Started ? batchPrices[restaurant - 1] : 0m;

    public bool CanAfford(int restaurant) =>
        restaurant >= 1 && restaurant <= rates.Length && Balance >= OrderCost(restaurant);

    public bool TryOrder(int restaurant, double now)
    {
        if (!CanAfford(restaurant) || Remaining(now) <= 0)
            return false;

        // Automatic refills continue the same clock across batch boundaries.
        if (RemainingPlates == 0 && (!Started || !autoOrder))
        {
            washStart = now;
            washedSinceStart = 0;
        }
        OrderCosts += OrderCost(restaurant);
        deadline ??= now + duration;
        batches.Enqueue(rates[restaurant - 1]);
        RemainingPlates += BatchSize;
        return true;
    }

    public bool TryAutoOrder(double now)
    {
        if (!autoOrder || RemainingPlates != 0 || (autoWash && Remaining(now) < AutoWashSeconds))
            return false;

        for (int level = rates.Length; level > 0; level--)
            if (TryOrder(level, now))
                return true;
        return false;
    }

    public float WashProgress(double now) =>
        (float)((now - washStart) / AutoWashSeconds - washedSinceStart);

    public bool TryAutoWash(double now, bool golden)
    {
        // Use scheduled completion times so slower frames don't reduce throughput.
        double due = washStart + (washedSinceStart + 1) * AutoWashSeconds;
        if (!autoWash || !Started || due > now || due > deadline.Value || RemainingPlates == 0)
            return false;

        washedSinceStart++;
        CreditPlate(golden);
        TryAutoOrder(due);
        return true;
    }

    public bool TryCompletePlate(double now, bool golden)
    {
        if (autoWash || awaitingPlate || RemainingPlates == 0 || Remaining(now) <= 0)
            return false;

        CreditPlate(golden);
        TryAutoOrder(now);
        awaitingPlate = true;
        return true;
    }

    private void CreditPlate(bool golden)
    {
        LastPayment = golden ? GoldenRate : CurrentRate;
        if (golden)
        {
            GoldenPlates++;
            GoldenEarnings += LastPayment;
        }
        else
        {
            RegularPlates++;
            RegularEarnings += LastPayment;
        }

        RemainingPlates--;
        if (RemainingPlates % BatchSize == 0)
            batches.Dequeue();
    }

    public void BeginNextPlate() => awaitingPlate = false;
}
