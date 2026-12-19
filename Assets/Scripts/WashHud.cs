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
    private readonly ShiftMenu menu;
    private int lastSeconds = -1;
    private int lastPlates = -1;

    public event Action<UpgradeType> OnUpgradeClicked;

    public WashHud(Transform parent)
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
        count = Label(bar, "Plates", 0, 0.33f, 26);
        clock = Label(bar, "Timer", 0.33f, 0.67f, 40);
        clock.rectTransform.anchoredPosition = Vector2.up * 12;
        deadline = Label(bar, "Payment countdown", 0.33f, 0.67f, 18);
        deadline.rectTransform.anchoredPosition = Vector2.down * 24;
        deadline.color = new Color32(107, 235, 193, 255);
        pay = Label(bar, "Earnings", 0.67f, 1, 26);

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
        if (lastPlates == round.Plates)
            return;

        lastPlates = round.Plates;
        count.text = $"Plates: {round.Plates}";
        pay.text = $"Earned: {Dollars(round.EarningsInDollars)}";
    }

    public void SetStats(WashUpgrades upgrades, decimal regularPrice, decimal goldenPrice, float goldenChance)
    {
        liveStats.text =
            $"Plate: {Dollars(regularPrice)}   |   Gold: {Dollars(goldenPrice)} ({goldenChance * 100f:0.#}%)   |   " +
            $"Soap: {upgrades.EraseStrength:0.##}   |   Sponge: {upgrades.BrushRadius:0.##}   |   Time: {upgrades.ShiftDuration:0.#}s";
    }

    public void SetDaysUntilPayment(int days)
    {
        deadline.text = days == 1 ? "1 day until payment" : $"{days} days until payment";
        menu.SetDeadline(deadline.text);
    }

    public void ShowSummary(WashRun run, WashRound round) => menu.ShowSummary(run, round);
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
        "$" + amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);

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