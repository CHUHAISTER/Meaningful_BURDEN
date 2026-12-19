using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class WashHud : IDisposable
{
    private readonly Text reward;
    private readonly RawImage glow;
    private readonly RectTransform screen;
    private readonly Text count;
    private readonly Text clock;
    private readonly Text deadline;
    private readonly Text pay;
    private readonly Text liveStats;
    private readonly Text orderPrompt;
    private readonly RectTransform orderPanel;
    private readonly Image[] orderRows;
    private readonly Text[] orderLabels;
    private WashUpgrades upgrades;
    private readonly ShiftMenu menu;
    private int lastSeconds = -1;
    private int lastPlates = -1;
    private int lastRemaining = -1;

    public event Action<UpgradeType> OnUpgradeClicked;

    public WashHud(Transform parent, int restaurantCount)
    {
        var canvas = new GameObject("Wash HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.transform.SetParent(parent, false);
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(900, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        screen = (RectTransform)canvas.transform;
        glow = new GameObject("Plate glow", typeof(RawImage)).GetComponent<RawImage>();
        glow.rectTransform.SetParent(screen, false);
        glow.texture = CreateGlow();
        glow.enabled = false;

        reward = Label(screen, "Payment", 0, 1, 52);
        reward.fontStyle = FontStyle.Bold;
        var shadow = reward.gameObject.AddComponent<Outline>();
        shadow.effectColor = new Color32(6, 67, 42, 230);
        shadow.effectDistance = new Vector2(2, -2);
        HideReward();

        var bar = Panel(canvas.transform, "Scoreboard", 86);
        count = Label(bar, "Plates", 0, 0.33f, 22);
        clock = Label(bar, "Timer", 0.33f, 0.67f, 40);
        clock.rectTransform.anchoredPosition = Vector2.up * 12;
        deadline = Label(bar, "Payment countdown", 0.33f, 0.67f, 18);
        deadline.rectTransform.anchoredPosition = Vector2.down * 24;
        deadline.color = new Color32(107, 235, 193, 255);
        pay = Label(bar, "Earnings", 0.67f, 1, 21);

        var statsBar = (RectTransform)Panel(canvas.transform, "Stats bar", 34);
        statsBar.anchoredPosition = new Vector2(0, -86);
        statsBar.GetComponent<Image>().color = new Color32(16, 35, 59, 210);
        liveStats = Label(statsBar, "Stats", 0, 1, 17);
        liveStats.color = Color.white;
        liveStats.fontStyle = FontStyle.Bold;
        liveStats.horizontalOverflow = HorizontalWrapMode.Overflow;
        liveStats.verticalOverflow = VerticalWrapMode.Overflow;
        liveStats.raycastTarget = false;
        liveStats.text = "Plate: -";

        orderPrompt = Label(screen, "Order prompt", 0.04f, 0.74f, 26);
        orderPrompt.rectTransform.anchoredPosition = Vector2.down * 35;
        orderPrompt.fontStyle = FontStyle.Bold;

        orderPanel = (RectTransform)Panel(screen, "Restaurants", 568);
        orderPanel.anchorMin = orderPanel.anchorMax = new Vector2(1, 0.5f);
        orderPanel.pivot = new Vector2(1, 0.5f);
        orderPanel.sizeDelta = new Vector2(220, 568);
        orderPanel.anchoredPosition = new Vector2(-12, -60);
        var title = Label(orderPanel, "Order size", 0, 1, 18);
        title.text = $"RESTAURANTS  /  +{WashRound.BatchSize}";
        title.fontStyle = FontStyle.Bold;
        title.rectTransform.anchorMin = Vector2.up;
        title.rectTransform.sizeDelta = new Vector2(0, 40);
        title.rectTransform.anchoredPosition = Vector2.down * 20;
        orderRows = new Image[restaurantCount];
        orderLabels = new Text[restaurantCount];
        float step = 520f / restaurantCount;
        for (int i = 0; i < restaurantCount; i++)
        {
            var row = (RectTransform)Panel(orderPanel, $"Restaurant {i + 1}", step - 5);
            row.sizeDelta = new Vector2(-16, step - 5);
            row.anchoredPosition = new Vector2(8, -40 - step * i);
            orderRows[i] = row.GetComponent<Image>();
            orderLabels[i] = Label(row, "Rate and cost", 0, 1, 16);
            orderLabels[i].fontStyle = FontStyle.Bold;
        }

        menu = new ShiftMenu(screen);
        menu.OnUpgradeClicked += HandleUpgradeClicked;
    }

    public void Show(WashRound round, int seconds)
    {
        if (lastSeconds != seconds)
        {
            lastSeconds = seconds;
            clock.text = $"{seconds / 60:00}:{seconds % 60:00}";
            clock.color = seconds <= 10 ? new Color32(255, 140, 108, 255) : Color.white;
        }
        if (lastPlates == round.Plates && lastRemaining == round.RemainingPlates)
            return;

        lastPlates = round.Plates;
        lastRemaining = round.RemainingPlates;
        count.text = $"Plates left: {lastRemaining}\nWashed: {lastPlates}";
        pay.text = $"Balance: {Dollars(round.Balance)}\nShift: {Dollars(round.NetEarnings)}";
        SetStats(round);
        RefreshOrders(round);
    }

    public void BeginOrders(WashUpgrades current)
    {
        upgrades = current;
        lastPlates = -1;
        orderPanel.gameObject.SetActive(true);
    }

    public void ShowOrderPrompt(bool started)
    {
        orderPrompt.enabled = true;
        orderPrompt.text = started ? "Order more plates to keep washing"
            : "Choose a restaurant to start the shift\nYour first order is free";
    }

    public void HideOrderPrompt() => orderPrompt.enabled = false;

    private void RefreshOrders(WashRound round)
    {
        for (int i = 0; i < orderRows.Length; i++)
        {
            int level = i + 1;
            bool unlocked = level <= upgrades.GetLevel(UpgradeType.Restaurant);
            bool available = round.CanAfford(level);
            var label = orderLabels[i];
            orderRows[i].color = available ? new Color32(107, 235, 193, 255)
                : unlocked ? new Color32(108, 65, 55, 255) : new Color32(34, 60, 87, 255);
            label.color = available ? new Color32(15, 32, 53, 255)
                : unlocked ? new Color32(255, 205, 175, 255) : new Color32(171, 193, 213, 255);
            string price = !unlocked ? $"Restaurant Lv. {level} required" :
                !round.Started ? $"Order {WashRound.BatchSize} free" : $"Order {WashRound.BatchSize} for {Dollars(round.OrderCost(level))}";
            label.text = $"#{level}   {Dollars(upgrades.RestaurantRate(level))} / plate\n{price}";
        }
    }

    public bool TryGetRestaurantAt(Vector2 point, out int restaurant)
    {
        for (int i = 0; i < orderRows.Length; i++)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(orderRows[i].rectTransform, point))
            {
                restaurant = i + 1;
                return true;
            }
        }
        restaurant = 0;
        return false;
    }

    private void SetStats(WashRound round)
    {
        string rate = round.RemainingPlates > 0
            ? $"Plate: {Dollars(round.CurrentRate)}   |   Gold: {Dollars(round.GoldenRate)} ({upgrades.GoldenChance * 100f:0.#}%)"
            : $"Restaurant level: {upgrades.GetLevel(UpgradeType.Restaurant)}";
        liveStats.text = rate + "   |   " +
            $"Soap: {upgrades.EraseStrength:0.##}   |   Sponge: {upgrades.BrushRadius:0.##}   |   Time: {upgrades.ShiftDuration:0.#}s";
    }

    public void SetDaysUntilPayment(int days)
    {
        deadline.text = days == 1 ? "1 day until payment" : $"{days} days until payment";
        menu.SetDeadline(deadline.text);
    }

    public void ShowSummary(WashRun run, WashRound round)
    {
        HideOrderPrompt();
        orderPanel.gameObject.SetActive(false);
        menu.ShowSummary(run, round);
    }
    public void ShowPayment(decimal balance) => menu.ShowPayment(balance);
    public void ShowPayment(decimal balance, WashUpgrades upgrades) => menu.ShowPayment(balance, upgrades);
    public void ShowPayment(decimal balance, WashUpgrades upgrades, decimal regularPrice, decimal goldenPrice, float goldenChance) =>
        menu.ShowPayment(balance, upgrades, regularPrice, goldenPrice, goldenChance);
    public void RefreshUpgrades(decimal balance, WashUpgrades upgrades) => menu.RefreshUpgrades(balance, upgrades);
    public void RefreshUpgrades(decimal balance, WashUpgrades upgrades, decimal regularPrice, decimal goldenPrice, float goldenChance) =>
        menu.RefreshUpgrades(balance, upgrades, regularPrice, goldenPrice, goldenChance);
    public bool ActionContains(Vector2 position) => menu.ActionContains(position);
    public bool TryGetUpgradeAt(Vector2 position, out UpgradeType upgrade) => menu.TryGetUpgradeAt(position, out upgrade);
    public void HideMenu() => menu.Hide();
    public void SetReward(decimal amount) => reward.text = "+" + Dollars(amount);

    internal static string Dollars(decimal amount) =>
        (amount < 0 ? "-$" : "$") + Math.Abs(amount).ToString("F2", System.Globalization.CultureInfo.InvariantCulture);

    private Vector2 CanvasOffset(Vector2 viewportPoint) =>
        Vector2.Scale(viewportPoint - Vector2.one * 0.5f, screen.rect.size);

    public void AnimateReward(float progress, Vector2 plateCenter)
    {
        float t = Mathf.Clamp01(progress);
        reward.enabled = true;
        reward.rectTransform.anchoredPosition = CanvasOffset(plateCenter)
            + Vector2.up * (screen.rect.height * t * (0.68f - 0.93f * t));
        reward.rectTransform.localScale = Vector3.one * (1f + 0.22f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 3f)));
        reward.color = new Color(0.23f, 1f, 0.44f, 1f - Mathf.SmoothStep(0, 1, (t - 0.55f) / 0.45f));
    }

    public void HideReward() => reward.enabled = false;

    public void SetGlow(float intensity, float plateHeightFraction, Vector2 plateCenter)
    {
        glow.enabled = intensity > 0;
        glow.rectTransform.anchoredPosition = CanvasOffset(plateCenter);
        glow.rectTransform.sizeDelta = Vector2.one * (screen.rect.height * plateHeightFraction * 1.5f);
        glow.color = new Color(1, 1, 1, intensity);
    }

    private void HandleUpgradeClicked(UpgradeType type) => OnUpgradeClicked?.Invoke(type);

    // Bake a soft white rim once and reuse it for every arrival.
    private static Texture2D CreateGlow()
    {
        const int size = 192;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++)
        {
            float x = (i % size + 0.5f) / size - 0.5f;
            float y = (i / size + 0.5f) / size - 0.5f;
            float distance = (Mathf.Sqrt(x * x + y * y) - 0.33f) / 0.075f;
            float alpha = 0.85f * Mathf.Exp(-distance * distance);
            pixels[i] = new Color(1, 1, 1, alpha);
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    public void Dispose()
    {
        if (menu != null)
            menu.OnUpgradeClicked -= HandleUpgradeClicked;
        if (glow != null)
            UnityEngine.Object.Destroy(glow.texture);
    }

    private static Transform Panel(Transform parent, string name, float height)
    {
        var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
        image.color = new Color32(16, 35, 59, 235);
        var rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = height > 0 ? Vector2.up : Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.up;
        rect.sizeDelta = new Vector2(0, height);
        return rect;
    }

    private static Text Label(Transform parent, string name, float left, float right, int size)
    {
        var text = new GameObject(name, typeof(Text)).GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        var rect = text.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(left, 0);
        rect.anchorMax = new Vector2(right, 1);
        rect.sizeDelta = Vector2.zero;
        return text;
    }
}
