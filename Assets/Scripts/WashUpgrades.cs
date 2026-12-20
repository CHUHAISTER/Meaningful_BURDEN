using System;
using UnityEngine;

public enum UpgradeType
{
    Restaurant,
    Soap,
    Sponge,
    Timer,
    GoldenPlate
}

[Serializable]
public class UpgradeConfig
{
    public UpgradeType type;
    public string label;
    [Min(0f)] public float baseCost = 10f;
    [Min(1f)] public float costMultiplier = 1.2f;
    [Min(1)] public int maxLevel = 10;
    public float baseValue;
    [Tooltip("Restaurant uses a payout multiplier. Other upgrades add this amount per level.")]
    public float valuePerLevel;
}

public sealed class WashUpgrades
{
    public const decimal GrowthPerPurchase = 1.17m;
    private decimal priceScale;
    public bool HasUpgradesLeft { get; private set; }
    private readonly UpgradeConfig[] _configs;
    private readonly int[] _levels;

    public WashUpgrades() : this(CreateDefaultConfigs())
    {
    }

    public WashUpgrades(UpgradeConfig[] configs)
    {
        _configs = BuildConfigTable(configs);
        _levels = new int[_configs.Length];
        Reset();
    }

    public static UpgradeConfig[] CreateDefaultConfigs()
    {
        return new[]
        {
            new UpgradeConfig { type = UpgradeType.Restaurant, label = "Restaurant", baseCost = 2f, costMultiplier = 1.7f, maxLevel = 10, baseValue = 0.5f, valuePerLevel = 1.4f },
            new UpgradeConfig { type = UpgradeType.Soap, label = "Soap", baseCost = 1f, costMultiplier = 1.5f, maxLevel = 10, baseValue = 0.25f, valuePerLevel = 0.08f },
            new UpgradeConfig { type = UpgradeType.Sponge, label = "Sponge", baseCost = 1f, costMultiplier = 1.5f, maxLevel = 10, baseValue = 0.12f, valuePerLevel = 0.025f },
            new UpgradeConfig { type = UpgradeType.Timer, label = "Timer", baseCost = 1.25f, costMultiplier = 1.5f, maxLevel = 10, baseValue = 30f, valuePerLevel = 3f },
            new UpgradeConfig { type = UpgradeType.GoldenPlate, label = "Golden Plate", baseCost = 1.25f, costMultiplier = 1.6f, maxLevel = 10, baseValue = 0.01f, valuePerLevel = 0.02f }
        };
    }

    public void ApplyConfigs(UpgradeConfig[] configs)
    {
        UpgradeConfig[] table = BuildConfigTable(configs);
        for (int i = 0; i < table.Length; i++)
        {
            _configs[i] = table[i];
            _levels[i] = Mathf.Clamp(_levels[i], 1, Mathf.Max(1, _configs[i].maxLevel));
        }
        RefreshProgress();
    }

    public int GetLevel(UpgradeType type) => _levels[(int)type];

    private void RefreshProgress()
    {
        int purchased = 0, available = 0;
        for (int i = 0; i < _levels.Length; i++)
        {
            purchased += _levels[i] - 1;
            available += _configs[i].maxLevel - 1;
        }
        HasUpgradesLeft = purchased < available;
        priceScale = 1m;
        for (int i = 0; i < purchased; i++)
            priceScale *= GrowthPerPurchase;
    }

    public int GetMaxLevel(UpgradeType type) => Mathf.Max(1, _configs[(int)type].maxLevel);

    public bool IsMaxed(UpgradeType type) => GetLevel(type) >= GetMaxLevel(type);

    public string GetLabel(UpgradeType type)
    {
        string label = _configs[(int)type].label;
        return string.IsNullOrWhiteSpace(label) ? type.ToString() : label;
    }

    public float GetValue(UpgradeType type)
    {
        if (type == UpgradeType.Restaurant)
            return (float)RegularPlatePrice;
        UpgradeConfig config = _configs[(int)type];
        return config.baseValue + (GetLevel(type) - 1) * config.valuePerLevel;
    }

    public decimal GetCost(UpgradeType type)
    {
        UpgradeConfig config = _configs[(int)type];
        return PriceAtLevel(config.baseCost, config.costMultiplier, GetLevel(type));
    }

    public bool TryBuy(UpgradeType type, ref decimal balance)
    {
        if (IsMaxed(type))
        {
            return false;
        }

        decimal cost = GetCost(type);
        if (balance < cost)
        {
            return false;
        }

        balance -= cost;
        _levels[(int)type]++;
        RefreshProgress();
        return true;
    }

    public void Reset()
    {
        for (int i = 0; i < _levels.Length; i++)
        {
            _levels[i] = 1;
        }
        RefreshProgress();
    }

    public decimal RegularPlatePrice => RestaurantRate(GetLevel(UpgradeType.Restaurant));

    public decimal RestaurantRate(int level)
    {
        var restaurant = _configs[(int)UpgradeType.Restaurant];
        return PriceAtLevel(restaurant.baseValue, restaurant.valuePerLevel, level);
    }

    public decimal BatchPrice(int restaurant) => PriceAtLevel(0.01f, 2f, restaurant);

    private decimal PriceAtLevel(float startingPrice, float multiplier, int level)
    {
        decimal rate = priceScale * (decimal)Mathf.Max(0f, startingPrice);
        decimal growth = (decimal)Mathf.Max(1f, multiplier);
        for (int i = 1; i < level; i++)
            rate *= growth;
        return Math.Round(rate, 2, MidpointRounding.AwayFromZero);
    }
    public float EraseStrength => Mathf.Clamp(GetValue(UpgradeType.Soap), 0.01f, 5f);
    public float BrushRadius => Mathf.Clamp(GetValue(UpgradeType.Sponge), 0.03f, 0.8f);
    public float ShiftDuration => Mathf.Max(1f, GetValue(UpgradeType.Timer));
    public float GoldenChance => Mathf.Clamp01(GetValue(UpgradeType.GoldenPlate));

    private static UpgradeConfig[] BuildConfigTable(UpgradeConfig[] source)
    {
        UpgradeConfig[] defaults = CreateDefaultConfigs();
        var table = new UpgradeConfig[defaults.Length];

        for (int i = 0; i < defaults.Length; i++)
        {
            table[i] = defaults[i];
        }

        if (source == null)
        {
            return table;
        }

        for (int i = 0; i < source.Length; i++)
        {
            UpgradeConfig entry = source[i];
            if (entry == null)
            {
                continue;
            }

            int index = (int)entry.type;
            if (index >= 0 && index < table.Length)
            {
                table[index] = new UpgradeConfig
                {
                    type = entry.type,
                    label = string.IsNullOrWhiteSpace(entry.label) ? defaults[index].label : entry.label,
                    baseCost = Mathf.Max(0f, entry.baseCost),
                    costMultiplier = Mathf.Max(1f, entry.costMultiplier),
                    maxLevel = Mathf.Max(1, entry.maxLevel),
                    baseValue = entry.baseValue,
                    valuePerLevel = entry.valuePerLevel
                };
            }
        }

        return table;
    }
}
