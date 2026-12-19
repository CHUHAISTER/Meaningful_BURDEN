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
    public float valuePerLevel;
}

public sealed class WashUpgrades
{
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
            new UpgradeConfig { type = UpgradeType.Restaurant, label = "Restaurant", baseCost = 1f, costMultiplier = 1.40f, maxLevel = 10, baseValue = 0f, valuePerLevel = 0.02f },
            new UpgradeConfig { type = UpgradeType.Soap, label = "Soap", baseCost = 5f, costMultiplier = 1.24f, maxLevel = 10, baseValue = 0.6f, valuePerLevel = 0.15f },
            new UpgradeConfig { type = UpgradeType.Sponge, label = "Sponge", baseCost = 15f, costMultiplier = 1.18f, maxLevel = 10, baseValue = 0.3f, valuePerLevel = 0.025f },
            new UpgradeConfig { type = UpgradeType.Timer, label = "Timer", baseCost = 50f, costMultiplier = 1.12f, maxLevel = 10, baseValue = 30f, valuePerLevel = 3f },
            new UpgradeConfig { type = UpgradeType.GoldenPlate, label = "Golden Plate", baseCost = 150f, costMultiplier = 1.196f, maxLevel = 10, baseValue = 0f, valuePerLevel = 0.02f }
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
    }

    public int GetLevel(UpgradeType type) => _levels[(int)type];

    public int GetMaxLevel(UpgradeType type) => Mathf.Max(1, _configs[(int)type].maxLevel);

    public bool IsMaxed(UpgradeType type) => GetLevel(type) >= GetMaxLevel(type);

    public string GetLabel(UpgradeType type)
    {
        string label = _configs[(int)type].label;
        return string.IsNullOrWhiteSpace(label) ? type.ToString() : label;
    }

    public float GetValue(UpgradeType type)
    {
        UpgradeConfig config = _configs[(int)type];
        return config.baseValue + (GetLevel(type) - 1) * config.valuePerLevel;
    }

    public float GetStep(UpgradeType type) => _configs[(int)type].valuePerLevel;

    public decimal GetCost(UpgradeType type)
    {
        UpgradeConfig config = _configs[(int)type];
        int level = GetLevel(type);
        float multiplier = Mathf.Max(1f, config.costMultiplier);
        float rawCost = Mathf.Max(0f, config.baseCost) * Mathf.Pow(multiplier, level - 1);
        return Math.Round((decimal)rawCost, 2, MidpointRounding.AwayFromZero);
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
        return true;
    }

    public void Reset()
    {
        for (int i = 0; i < _levels.Length; i++)
        {
            _levels[i] = 1;
        }
    }

    public decimal PlatePriceBonus => Math.Round((decimal)Mathf.Max(0f, (GetLevel(UpgradeType.Restaurant) - 1) * GetStep(UpgradeType.Restaurant)), 2, MidpointRounding.AwayFromZero);
    public float EraseStrength => Mathf.Clamp(GetValue(UpgradeType.Soap), 0.01f, 5f);
    public float BrushRadius => Mathf.Clamp(GetValue(UpgradeType.Sponge), 0.03f, 0.8f);
    public float ShiftDuration => Mathf.Max(1f, GetValue(UpgradeType.Timer));
    public float GoldenBonus => Mathf.Max(0f, (GetLevel(UpgradeType.GoldenPlate) - 1) * GetStep(UpgradeType.GoldenPlate));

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