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

    private readonly RectTransform root, summary, payment, action, payDebt;
    private readonly Text heading, actionText, balance, stats, deadline, hint;
    private readonly Text debtTarget, paid, outstanding, payText, paymentNote;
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

        var upgradesCard = Box(payment, "Upgrades", -194, -20, 360, 290, new Color32(119, 193, 255, 255));
        Title(upgradesCard, "Upgrades", 0, 118, 340, 24, Ink);
        upgradeRows = BuildUpgradeRows(upgradesCard);

        var debt = Box(payment, "Debt payments", 194, -20, 360, 290, new Color32(255, 177, 151, 255));
        Title(debt, "Debt payments", 0, 118, 340, 24, Ink);
        debtTarget = Label(debt, "", 0, 77, 324, 30, 18, Ink, TextAnchor.MiddleCenter);
        paid = Label(debt, "", 0, 45, 324, 30, 18, Ink, TextAnchor.MiddleCenter);
        outstanding = Label(debt, "", 0, 7, 332, 36, 23, Ink, TextAnchor.MiddleCenter);
        payDebt = Box(debt, "Pay debt", 0, -47, 324, 54, Ink);
        payText = Title(payDebt, "Pay", 0, 0, 312, 21, Mint);
        paymentNote = Label(debt, "", 0, -107, 332, 54, 16, Ink, TextAnchor.MiddleCenter);

        action = Box(root, "Continue", 0, -245, 360, 78, Mint);
        actionText = Title(action, "Continue", 0, 0, 350, 26, Ink);
        hint = Title(root, "Click or press Enter", 0, -311, 700, 17, Muted);
        Hide();
    }

    public void Hide() => root.gameObject.SetActive(false);

    public bool ActionContains(Vector2 point) =>
        action.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(action, point, GetEventCamera());

    public bool PaymentContains(Vector2 point) =>
        payDebt.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(payDebt, point, GetEventCamera());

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
        heading.resizeTextMaxSize = run.Finished ? 32 : 42;
        heading.text = $"Shift {run.CompletedShifts} complete";
        deadline.text = $"Day {run.CompletedShifts} of {WashRun.ShiftCount}   |   Current debt: {Dollars(run.Outstanding)}   |   Due day {run.DueDay}";
        SetRow(regular, round.RegularPlates, round.RegularEarnings);
        SetRow(gold, round.GoldenPlates, round.GoldenEarnings);
        SetRow(orders, round.BatchesOrdered, -round.OrderCosts, false);
        SetRow(total, round.Plates, round.NetEarnings, false);
        Show(true);
        if (run.Finished)
        {
            deadline.text = run.Won
                ? $"Day {run.CompletedShifts}   |   Paid: {Dollars(run.Paid)}   |   Balance: {Dollars(run.Balance)}"
                : $"Day {run.DueDay}   |   Target: {Dollars(run.Target)}   |   Short by {Dollars(run.Outstanding - run.Balance)}";
            heading.text = run.Won
                ? "Congratulations! You're out of debt!"
                : "You've been taken to debtors' prison.";
            actionText.text = "Play Again";
        }
    }

    public void ShowPayment(WashRun run, WashUpgrades upgrades, decimal goldenPrice)
    {
        Show(false);
        heading.text = run.PaymentRequired ? "Payment due" : "Payment";
        deadline.text = $"Day {run.CompletedShifts} of {WashRun.ShiftCount}   |   Final target: {Dollars(WashRun.FinalTarget)}";
        balance.text = "Available balance   " + Dollars(run.Balance);
        debtTarget.text = $"Target by day {run.DueDay}: {Dollars(run.Target)}";
        paid.text = $"Paid so far: {Dollars(run.Paid)}";
        outstanding.text = $"Current debt: {Dollars(run.Outstanding)}";
        payText.text = run.Outstanding == 0m ? "Paid to date" : run.PaymentAmount > 0m
            ? $"Pay {Dollars(run.PaymentAmount)}" : "No funds";
        payDebt.GetComponent<Image>().color = run.PaymentAmount > 0m ? Ink : LockedBg;
        payText.color = run.PaymentAmount > 0m ? Mint : Color.white;
        paymentNote.text = run.NextTarget.HasValue
            ? $"Next target on day {run.DueDay + WashRun.ShiftsPerPeriod}: {Dollars(run.NextTarget.Value)}"
            : "Final payment period";
        if (run.PaymentRequired)
        {
            action.gameObject.SetActive(false);
            hint.rectTransform.anchoredPosition = new Vector2(0, -240);
            hint.text = run.CompletedShifts == WashRun.ShiftCount
                ? "Pay the remaining debt to finish the game."
                : "Pay the remaining debt to unlock upgrades and the next shift.";
        }
        stats.text =
            $"Best rate: {Dollars(upgrades.RegularPlatePrice)}   |   Gold: {Dollars(goldenPrice)} ({upgrades.GoldenChance * 100f:0.#}%)   |   " +
            $"Soap: {upgrades.EraseStrength:0.##}   |   Sponge: {upgrades.BrushRadius:0.##}   |   Time: {upgrades.ShiftDuration:0.#}s";

        for (int i = 0; i < upgradeRows.Length; i++)
        {
            var row = upgradeRows[i];
            int level = upgrades.GetLevel(row.Type);
            int maxLevel = upgrades.GetMaxLevel(row.Type);
            bool maxed = upgrades.IsMaxed(row.Type);
            decimal cost = upgrades.GetCost(row.Type);
            bool affordable = run.CanUpgrade && !maxed && run.Balance >= cost;

            row.NameText.text = $"{upgrades.GetLabel(row.Type)}  Lv.{level}/{maxLevel}";
            if (row.Type == UpgradeType.AutoOrder || row.Type == UpgradeType.AutoWash)
                row.NameText.text = upgrades.GetLabel(row.Type) + (row.Type == UpgradeType.AutoWash ? $" ({WashRound.AutoWashSeconds:0.0}s)" : " (best rate)");
            if (row.Type == UpgradeType.Restaurant && !maxed)
                row.NameText.text += $"  > {Dollars(upgrades.RestaurantRate(level + 1))}";
            row.CostText.text = maxed ? (maxLevel == 2 ? "ON" : "MAX") : Dollars(cost);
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
        action.gameObject.SetActive(true);
        hint.rectTransform.anchoredPosition = new Vector2(0, -311);
        hint.text = "Click or press Enter";
        actionText.text = report ? "Continue to Payment" : "Next Shift";
        root.gameObject.SetActive(true);
    }

    private UpgradeRow[] BuildUpgradeRows(RectTransform card)
    {
        var types = (UpgradeType[])Enum.GetValues(typeof(UpgradeType));
        var rows = new UpgradeRow[types.Length];
        float startY = 78f;
        float stepY = 33f;

        for (int i = 0; i < types.Length; i++)
        {
            UpgradeType type = types[i];
            float y = startY - i * stepY;

            var rect = Box(card, type + " button", 0, y, 332, 30, AffordableBg);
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

            var nameText = Label(rect, type.ToString(), -51, 0, 214, 28, 15, Color.white, TextAnchor.MiddleLeft);
            var costText = Label(rect, "", 109, 0, 100, 28, 15, Mint, TextAnchor.MiddleRight);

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
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 12;
        label.resizeTextMaxSize = size;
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
