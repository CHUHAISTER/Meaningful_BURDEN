using UnityEngine;
using UnityEngine.UI;
using static WashHud;

public sealed class ShiftMenu
{
    private static readonly Color Ink = new Color32(15, 32, 53, 255);
    private static readonly Color Mint = new Color32(107, 235, 193, 255);
    private static readonly Color Muted = new Color32(174, 199, 222, 255);
    private readonly RectTransform root, summary, payment, action;
    private readonly Text heading, actionText, balance, deadline;
    private readonly (Text Count, Text Amount) regular, gold, total;
    private readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    public ShiftMenu(RectTransform screen)
    {
        root = Box(screen, "Shift menu", 0, 0, 0, 0, Ink);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        heading = Title(root, "Shift", 0, 253, 800, 42, Color.white);
        deadline = Title(root, "Payment countdown", 0, 310, 800, 22, Mint);
        summary = Box(root, "Breakdown", 0, 12, 780, 344, new Color32(27, 52, 80, 255));
        Row(125, "TYPE", "WASHED", "EACH", "SUBTOTAL", Muted, 18);
        regular = Row(53, "Regular", "", Dollars(WashRound.DollarsPerPlate), "", Color.white, 26);
        gold = Row(-15, "Golden", "", Dollars(WashRound.DollarsPerGoldenPlate), "",
            new Color32(255, 209, 86, 255), 26);
        Box(summary, "Divider", 0, -61, 710, 2, Muted);
        total = Row(-112, "Total", "", "", "", Mint, 30);

        payment = Box(root, "Payment", 0, 0, 780, 390, Ink);
        balance = Title(payment, "Balance", 0, 139, 780, 32, Mint);
        Card(-194, "Upgrades", new Color32(119, 193, 255, 255));
        Card(194, "Debt payments", new Color32(255, 161, 132, 255));

        action = Box(root, "Continue", 0, -245, 360, 78, Mint);
        actionText = Title(action, "Continue", 0, 0, 350, 26, Ink);
        Title(root, "Click or press Enter", 0, -311, 600, 17, Muted);
        Hide();
    }

    public void Hide() => root.gameObject.SetActive(false);

    public void SetDeadline(string message) => deadline.text = message;

    public bool ActionContains(Vector2 point) =>
        RectTransformUtility.RectangleContainsScreenPoint(action, point);

    public void ShowSummary(WashRun run, WashRound round)
    {
        heading.fontSize = run.Finished ? 32 : 42;
        heading.text = $"Shift {run.CompletedShifts} complete";
        SetRow(regular, round.RegularPlates, round.RegularEarnings);
        SetRow(gold, round.GoldenPlates, round.GoldenEarnings);
        SetRow(total, round.Plates, round.EarningsInDollars);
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
        Show(false);
    }

    private void Show(bool report)
    {
        summary.gameObject.SetActive(report);
        payment.gameObject.SetActive(!report);
        actionText.text = report ? "Continue to Payment" : "Next Shift";
        root.gameObject.SetActive(true);
    }

    private void Card(float x, string name, Color color)
    {
        var card = Box(payment, name, x, -39, 360, 225, color);
        Title(card, name, 0, 18, 350, 30, Ink);
        Title(card, "Coming soon", 0, -30, 350, 19, Ink);
    }

    private (Text Count, Text Amount) Row(float y, string name, string count, string price, string amount, Color color, int size)
    {
        Title(summary, name, -278, y, 200, size, color);
        var quantity = Title(summary, count, -82, y, 160, size, color);
        Title(summary, price, 94, y, 160, size, color);
        var subtotal = Title(summary, amount, 275, y, 200, size, color);
        quantity.gameObject.name = name + " count";
        subtotal.gameObject.name = name + " subtotal";
        return (quantity, subtotal);
    }

    private static void SetRow((Text Count, Text Amount) row, int count, decimal amount)
    {
        row.Count.text = count.ToString();
        row.Amount.text = Dollars(amount);
    }

    private Text Title(Transform parent, string value, float x, float y, float width, int size, Color color)
    {
        var label = new GameObject(value, typeof(Text)).GetComponent<Text>();
        Place(label.rectTransform, parent, x, y, width, 64);
        label.font = font;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.text = value;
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
