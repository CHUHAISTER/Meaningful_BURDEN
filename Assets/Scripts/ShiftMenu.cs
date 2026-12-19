using System;
using UnityEngine;
using UnityEngine.UI;
using static WashHud;

public sealed class ShiftMenu
{
    private static readonly Color Ink = new Color32(15, 32, 53, 255);
    private static readonly Color Mint = new Color32(107, 235, 193, 255);
    private static readonly Color Muted = new Color32(174, 199, 222, 255);
    private static readonly Color AffordableBg = new Color32(23, 52, 82, 255);
    private static readonly Color LockedBg = new Color32(68, 108, 145, 255);
    private static readonly Color MaxedBg = new Color32(34, 92, 79, 255);

    private readonly RectTransform root, summary, payment, action;
    private readonly Text heading, actionText, balance, stats, deadline;
    private readonly (Text Count, Text Price, Text Amount) regular, gold, orders, total;
    private readonly UpgradeRow[] upgradeRows;
    private readonly Canvas canvas;
    private readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    public event Action<UpgradeType> OnUpgradeClicked;

    private sealed class UpgradeRow
    {
        public UpgradeType Type;
        public RectTransform Rect;
        public Image Background;
        public Button Button;
        public Text NameText;
        public Text CostText;
    }

    public ShiftMenu(RectTransform screen)
    {
        canvas = screen.GetComponentInParent<Canvas>();

        root = Box(screen, "Shift menu", 0, 0, 0, 0, Ink);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        heading = Title(root, "Shift", 0, 253, 800, 42, Color.white);
        deadline = Title(root, "Payment countdown", 0, 310, 800, 22, Mint);
        summary = Box(root, "Breakdown", 0, 12, 780, 344, new Color32(27, 52, 80, 255));
        Row(132, "TYPE", "COUNT", "AVERAGE", "SUBTOTAL", Muted, 18);
        regular = Row(78, "Regular", "", "", "", Color.white, 25);
        gold = Row(24, "Golden", "", "", "",
            new Color32(255, 209, 86, 255), 26);
        orders = Row(-30, "Batches", "", "", "", Muted, 24);
        Box(summary, "Divider", 0, -69, 710, 2, Muted);
        total = Row(-115, "Net", "", "", "", Mint, 28);

        payment = Box(root, "Payment", 0, 0, 780, 450, Ink);
        balance = Title(payment, "Balance", 0, 180, 780, 32, Mint);
        stats = Label(payment, "", 0, 145, 780, 32, 16, new Color32(225, 240, 255, 255), TextAnchor.MiddleCenter);
        stats.horizontalOverflow = HorizontalWrapMode.Overflow;
        stats.verticalOverflow = VerticalWrapMode.Overflow;

        var upgradesCard = Box(payment, "Upgrades", -194, -20, 360, 290, new Color32(119, 193, 255, 255));
        Title(upgradesCard, "Upgrades", 0, 118, 340, 24, Ink);
        upgradeRows = BuildUpgradeRows(upgradesCard);

        Card(194, "Debt payments", new Color32(255, 161, 132, 255), -20, 290);

        action = Box(root, "Continue", 0, -245, 360, 78, Mint);
        actionText = Title(action, "Continue", 0, 0, 350, 26, Ink);
        Title(root, "Click or press Enter", 0, -311, 600, 17, Muted);
        Hide();
    }

    public void Hide() => root.gameObject.SetActive(false);

    public void SetDeadline(string message) => deadline.text = message;

    public bool ActionContains(Vector2 point) =>
        RectTransformUtility.RectangleContainsScreenPoint(action, point, GetEventCamera());

    public bool TryGetUpgradeAt(Vector2 point, out UpgradeType upgrade)
    {
        Camera cam = GetEventCamera();
        for (int i = 0; i < upgradeRows.Length; i++)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(upgradeRows[i].Rect, point, cam))
            {
                upgrade = upgradeRows[i].Type;
                return true;
            }
        }

        upgrade = default;
        return false;
    }

    public void ShowSummary(WashRun run, WashRound round)
    {
        heading.fontSize = run.Finished ? 32 : 42;
        heading.text = $"Shift {run.CompletedShifts} complete";
        SetRow(regular, round.RegularPlates, round.RegularEarnings);
        SetRow(gold, round.GoldenPlates, round.GoldenEarnings);
        SetRow(orders, round.BatchesOrdered, -round.OrderCosts, false);
        SetRow(total, round.Plates, round.NetEarnings, false);
        Show(true);
        if (run.Finished)
        {
            deadline.text = $"Shift {run.CompletedShifts}   |   Final balance: {Dollars(run.Balance)}   |   Debt: {Dollars(WashRun.Debt)}";
            heading.text = run.DebtCovered
                ? "Congratulations! You're out of debt!"
                : "You've been taken to debtors' prison.";
            actionText.text = "Play Again";
        }
    }

    public void ShowPayment(decimal amount)
    {
        heading.text = "Payment";
        balance.text = "Available balance   " + Dollars(amount);
        stats.text = "";
        Show(false);
    }

    public void ShowPayment(decimal amount, WashUpgrades upgrades)
    {
        RefreshUpgrades(amount, upgrades);
        heading.text = "Payment";
        Show(false);
    }

    public void ShowPayment(decimal amount, WashUpgrades upgrades, decimal regularPrice, decimal goldenPrice, float goldenChance)
    {
        RefreshUpgrades(amount, upgrades, regularPrice, goldenPrice, goldenChance);
        heading.text = "Payment";
        Show(false);
    }

    public void RefreshUpgrades(decimal amount, WashUpgrades upgrades)
    {
        decimal regularPrice = upgrades.RegularPlatePrice;
        decimal goldenPrice = Math.Round(regularPrice * WashRound.DefaultGoldenMultiplier, 2, MidpointRounding.AwayFromZero);
        RefreshUpgrades(amount, upgrades, regularPrice, goldenPrice, upgrades.GoldenChance);
    }

    public void RefreshUpgrades(decimal amount, WashUpgrades upgrades, decimal regularPrice, decimal goldenPrice, float goldenChance)
    {
        balance.text = "Available balance   " + Dollars(amount);
        stats.text =
            $"Best rate: {Dollars(regularPrice)}   |   Gold: {Dollars(goldenPrice)} ({goldenChance * 100f:0.#}%)   |   " +
            $"Soap: {upgrades.EraseStrength:0.##}   |   Sponge: {upgrades.BrushRadius:0.##}   |   Time: {upgrades.ShiftDuration:0.#}s";

        for (int i = 0; i < upgradeRows.Length; i++)
        {
            var row = upgradeRows[i];
            int level = upgrades.GetLevel(row.Type);
            int maxLevel = upgrades.GetMaxLevel(row.Type);
            bool maxed = upgrades.IsMaxed(row.Type);
            decimal cost = upgrades.GetCost(row.Type);
            bool affordable = !maxed && amount >= cost;

            row.NameText.text = $"{upgrades.GetLabel(row.Type)}  Lv.{level}/{maxLevel}";
            row.CostText.text = maxed ? "MAX" : Dollars(cost);
            row.Button.interactable = affordable;

            if (maxed)
            {
                row.Background.color = MaxedBg;
                row.NameText.color = Mint;
                row.CostText.color = Mint;
            }
            else if (affordable)
            {
                row.Background.color = AffordableBg;
                row.NameText.color = Color.white;
                row.CostText.color = Mint;
            }
            else
            {
                row.Background.color = LockedBg;
                row.NameText.color = new Color32(220, 232, 244, 255);
                row.CostText.color = new Color32(220, 232, 244, 255);
            }
        }
    }

    private void Show(bool report)
    {
        summary.gameObject.SetActive(report);
        payment.gameObject.SetActive(!report);
        actionText.text = report ? "Continue to Payment" : "Next Shift";
        root.gameObject.SetActive(true);
    }

    private UpgradeRow[] BuildUpgradeRows(RectTransform card)
    {
        var types = (UpgradeType[])Enum.GetValues(typeof(UpgradeType));
        var rows = new UpgradeRow[types.Length];
        float startY = 74f;
        float stepY = 42f;

        for (int i = 0; i < types.Length; i++)
        {
            UpgradeType type = types[i];
            float y = startY - i * stepY;

            var rect = Box(card, type + " button", 0, y, 324, 36, AffordableBg);
            var bg = rect.GetComponent<Image>();
            bg.raycastTarget = true;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color32(220, 240, 255, 255);
            colors.pressedColor = Mint;
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(() => OnUpgradeClicked?.Invoke(type));

            var nameText = Label(rect, type.ToString(), -57, 0, 186, 32, 16, Color.white, TextAnchor.MiddleLeft);
            var costText = Label(rect, "", 96, 0, 110, 32, 16, Mint, TextAnchor.MiddleRight);
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            nameText.verticalOverflow = VerticalWrapMode.Overflow;
            costText.horizontalOverflow = HorizontalWrapMode.Overflow;
            costText.verticalOverflow = VerticalWrapMode.Overflow;

            rows[i] = new UpgradeRow
            {
                Type = type,
                Rect = rect,
                Background = bg,
                Button = button,
                NameText = nameText,
                CostText = costText
            };
        }

        return rows;
    }

    private Camera GetEventCamera()
    {
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            return canvas.worldCamera;
        }

        return null;
    }

    private void Card(float x, string name, Color color, float y, float height)
    {
        var card = Box(payment, name, x, y, 360, height, color);
        Title(card, name, 0, 18, 350, 30, Ink);
        Title(card, "Coming soon", 0, -30, 350, 19, Ink);
    }

    private (Text Count, Text Price, Text Amount) Row(float y, string name, string count, string price, string amount, Color color, int size)
    {
        Title(summary, name, -278, y, 200, size, color);
        var quantity = Title(summary, count, -82, y, 160, size, color);
        var each = Title(summary, price, 94, y, 160, size, color);
        var subtotal = Title(summary, amount, 275, y, 200, size, color);
        quantity.gameObject.name = name + " count";
        each.gameObject.name = name + " price";
        subtotal.gameObject.name = name + " subtotal";
        return (quantity, each, subtotal);
    }

    private static void SetRow((Text Count, Text Price, Text Amount) row, int count, decimal amount, bool average = true)
    {
        row.Count.text = count.ToString();
        row.Price.text = average && count > 0 ? Dollars(amount / count) : "";
        row.Amount.text = Dollars(amount);
    }

    private Text Title(Transform parent, string value, float x, float y, float width, int size, Color color) =>
        Label(parent, value, x, y, width, 64, size, color, TextAnchor.MiddleCenter);

    private Text Label(Transform parent, string value, float x, float y, float width, float height, int size, Color color, TextAnchor alignment)
    {
        var label = new GameObject(value, typeof(Text)).GetComponent<Text>();
        Place(label.rectTransform, parent, x, y, width, height);
        label.font = font;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.alignment = alignment;
        label.color = color;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
        Place(image.rectTransform, parent, x, y, w, h);
        image.color = color;
        return image.rectTransform;
    }

    private static void Place(RectTransform rect, Transform parent, float x, float y, float w, float h)
    {
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
    }
}
