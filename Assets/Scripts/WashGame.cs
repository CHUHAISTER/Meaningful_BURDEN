using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Close input before PlateScrubber.Update on the frame the round expires.
[DefaultExecutionOrder(-100)]
public sealed class WashGame : MonoBehaviour
{
    [SerializeField] private PlateScrubber scrubber;
    [SerializeField] private Transform plate;
    [SerializeField] private Camera gameCamera;
    [SerializeField, Min(0.1f)] private float swapDuration = 0.7f;
    [SerializeField, Min(1f)] private float goldenPlateMultiplier = (float)WashRound.DefaultGoldenMultiplier;

    [Header("Upgrades")]
    [SerializeField] private UpgradeConfig[] upgradeConfigs = WashUpgrades.CreateDefaultConfigs();

    private WashRound round;
    private WashHud hud;
    private WashUpgrades upgrades;
    private Vector3 plateHome;
    private Vector3 overlayHome;
    private Vector3 plateScale;
    private SpriteRenderer plateRenderer;
    private Renderer foamRenderer;
    private Color plateColor;
    private double? rewardStart;
    private const double RewardDuration = 0.45;
    private const float PulseDuration = 0.5f;
    private double swapStart;
    private bool swapping;
    private bool incoming;
    private enum Phase { Shift, Summary, Payment, Final }
    private Phase phase;
    private WashRun run;
    private bool golden;
    private Color regularColor;

    private decimal CurrentRegularPrice => upgrades.RegularPlatePrice;
    private decimal GoldenMultiplier => (decimal)Mathf.Max(1f, goldenPlateMultiplier);
    private decimal CurrentGoldenPrice => CurrentRegularPrice * GoldenMultiplier;
    private float CurrentGoldenChance => upgrades.GoldenChance;

    private void Start()
    {
        plateHome = plate.position;
        overlayHome = scrubber.transform.position;
        plateScale = plate.localScale;
        plateRenderer = plate.GetComponent<SpriteRenderer>();
        foamRenderer = scrubber.GetComponent<Renderer>();
        regularColor = plateRenderer.color;

        upgrades = new WashUpgrades(upgradeConfigs);
        run = new WashRun(upgrades);
        scrubber.SetBrushStats(upgrades.BrushRadius, upgrades.EraseStrength);

        hud = new WashHud(transform, upgrades.GetMaxLevel(UpgradeType.Restaurant));
        scrubber.OnProgressChanged += RevealPlate;
        scrubber.OnPlateCleaned += CompletePlate;
        BeginRound();
    }

    private void OnDestroy()
    {
        hud?.Dispose();
        if (scrubber != null)
        {
            scrubber.OnProgressChanged -= RevealPlate;
            scrubber.OnPlateCleaned -= CompletePlate;
        }
    }

    private void BeginRound()
    {
        if (!run.TryStartShift())
            return;

        round = new WashRound(upgrades, GoldenMultiplier, run.Balance);
        phase = Phase.Shift;
        hud.ShowDeadline(run);
        hud.HideMenu();
        hud.BeginOrders(upgrades);
        HidePlate();
        double now = Time.timeAsDouble;
        if (round.TryAutoOrder(now))
            ShowFirstPlate(now);
        hud.Show(round, (int)Math.Ceiling(upgrades.ShiftDuration));
    }

    private void HidePlate()
    {
        swapping = false;
        scrubber.enabled = false;
        plateRenderer.enabled = foamRenderer.enabled = false;
        hud.ShowOrderPrompt(round.Started);
    }

    private void Order(int restaurant, double now)
    {
        bool needsPlate = round.RemainingPlates == 0 && !swapping;
        if (!round.TryOrder(restaurant, now) || !needsPlate)
            return;

        ShowFirstPlate(now);
    }

    private void ShowFirstPlate(double now)
    {
        plateRenderer.enabled = foamRenderer.enabled = true;
        hud.HideOrderPrompt();
        PreparePlate();
        scrubber.enabled = false;
        if (upgrades.AutoWash)
        {
            MovePlate(Vector3.zero);
            return;
        }
        swapping = incoming = true;
        swapStart = now - PulseDuration - swapDuration * 0.5;
        AnimateSwap(PulseDuration + swapDuration * 0.5f);
    }

    private void Update()
    {
        if (phase != Phase.Shift)
        {
            var pointer = Pointer.current;
            bool pointerDown = pointer != null && pointer.press.wasPressedThisFrame;
            Vector2 point = pointerDown ? pointer.position.ReadValue() : Vector2.zero;

            if (phase == Phase.Payment && pointerDown)
            {
                if (hud.PaymentContains(point))
                {
                    if (run.TryPayDebt())
                    {
                        if (run.Won)
                        {
                            phase = Phase.Final;
                            hud.ShowSummary(run, round);
                        }
                        else
                            ShowPayment();
                    }
                    return;
                }
                if (hud.TryGetUpgradeAt(point, out UpgradeType upgrade))
                {
                    HandleUpgradeClicked(upgrade);
                    return;
                }
            }

            bool actionClicked = pointerDown && hud.ActionContains(point);
            if (!actionClicked && Keyboard.current?.enterKey.wasPressedThisFrame != true)
                return;

            if (phase == Phase.Summary)
            {
                ShowPayment();
            }
            else
            {
                if (phase == Phase.Final)
                {
                    upgrades.ApplyConfigs(upgradeConfigs);
                    upgrades.Reset();
                    run = new WashRun(upgrades);
                    scrubber.SetBrushStats(upgrades.BrushRadius, upgrades.EraseStrength);
                }
                BeginRound();
            }
            return;
        }

        double now = Time.timeAsDouble;
        int seconds = (int)Math.Ceiling(round.Remaining(now));
        if (upgrades.AutoWash && round.RemainingPlates > 0)
            UpdateAutoWash(now);

        var input = Pointer.current;
        if (seconds > 0 && input != null && input.press.wasPressedThisFrame &&
            hud.TryGetRestaurantAt(input.position.ReadValue(), out int restaurant))
            Order(restaurant, now);

        hud.Show(round, seconds);
        if (seconds == 0)
        {
            run.FinishShift(round.NetEarnings);
            phase = run.Finished ? Phase.Final : Phase.Summary;
            hud.ShowSummary(run, round);
            swapping = false;
            scrubber.enabled = false;
            MovePlate(Vector3.zero);
            SetPulse(0);
            rewardStart = null;
            hud.HideReward();
            return;
        }

        if (swapping)
            AnimateSwap((float)(now - swapStart));

        if (rewardStart.HasValue)
        {
            float progress = (float)((now - rewardStart.Value) / RewardDuration);
            if (progress < 1f)
                hud.AnimateReward(progress, gameCamera.WorldToViewportPoint(plateHome));
            else
            {
                hud.HideReward();
                rewardStart = null;
            }
        }
    }

    private void ShowPayment()
    {
        phase = Phase.Payment;
        hud.ShowPayment(run, upgrades, CurrentGoldenPrice);
    }

    private void HandleUpgradeClicked(UpgradeType type)
    {
        if (phase != Phase.Payment || !run.TryBuyUpgrade(type))
            return;

        ShowPayment();
        scrubber.SetBrushStats(upgrades.BrushRadius, upgrades.EraseStrength);
    }

    private void CompletePlate()
    {
        if (phase != Phase.Shift || !round.TryCompletePlate(Time.timeAsDouble, golden))
            return;

        scrubber.enabled = false;
        swapping = true;
        incoming = false;
        swapStart = Time.timeAsDouble;
        ShowReward(swapStart);
    }

    private void UpdateAutoWash(double now)
    {
        while (round.TryAutoWash(now, golden))
        {
            ShowReward(now);
            if (round.RemainingPlates == 0)
            {
                HidePlate();
                return;
            }
            PreparePlate();
        }

        float progress = Mathf.Clamp01(round.WashProgress(now));
        scrubber.SetAutoProgress(progress);
    }

    private void ShowReward(double now)
    {
        rewardStart = now;
        hud.SetReward(round.LastPayment);
        hud.AnimateReward(0f, gameCamera.WorldToViewportPoint(plateHome));
    }

    private void PreparePlate()
    {
        golden = UnityEngine.Random.value < CurrentGoldenChance;
        plateColor = regularColor;
        plateRenderer.color = plateColor;
        scrubber.ResetPlate();
    }

    private void RevealPlate(float progress)
    {
        if (golden && progress > 0 && plateColor == regularColor)
        {
            plateColor = new Color32(255, 184, 20, 255);
            plateRenderer.color = plateColor;
        }
    }

    private void AnimateSwap(float elapsed)
    {
        if (!incoming)
        {
            float t = Mathf.Clamp01(elapsed / PulseDuration);
            SetPulse(0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * t));
            if (elapsed < PulseDuration)
                return;
        }

        elapsed -= PulseDuration;
        float half = swapDuration * 0.5f;
        float radius = scrubber.transform.lossyScale.x * 0.5f + 0.2f;
        float height = gameCamera.orthographicSize;
        if (elapsed < half && !incoming)
        {
            float exit = elapsed / half;
            MovePlate(Vector3.left * ((height * gameCamera.aspect + radius) * exit * exit));
            return;
        }

        // Reuse the same plate and texture once both layers are outside the view.
        if (!incoming)
        {
            if (round.RemainingPlates == 0)
            {
                HidePlate();
                return;
            }
            PreparePlate();
            incoming = true;
        }

        float entry = Mathf.Clamp01((swapDuration - elapsed) / half);
        float entryDistance = plateHome.y - gameCamera.transform.position.y + height + radius;
        MovePlate(Vector3.down * (entryDistance * entry * entry));
        if (elapsed < swapDuration)
            return;

        swapping = false;
        round.BeginNextPlate();
        scrubber.enabled = true;
    }

    private void SetPulse(float intensity)
    {
        float scale = 1f + 0.1f * intensity;
        plate.localScale = plateScale * scale;
        plateRenderer.color = Color.Lerp(plateColor, Color.white, intensity);
        Bounds bounds = plateRenderer.bounds;
        hud.SetGlow(intensity, bounds.size.x / (2f * gameCamera.orthographicSize),
            gameCamera.WorldToViewportPoint(bounds.center));
    }

    private void MovePlate(Vector3 shift)
    {
        plate.position = plateHome + shift;
        scrubber.transform.position = overlayHome + shift;
    }
}
