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

    private WashRound round;
    private WashHud hud;
    private Vector3 plateHome;
    private Vector3 overlayHome;
    private Vector3 plateScale;
    private SpriteRenderer plateRenderer;
    private Color plateColor;
    private double? rewardStart;
    private const float PulseDuration = 0.5f;
    private double swapStart;
    private bool swapping;
    private bool incoming;
    private enum Phase { Shift, Summary, Payment, Final }
    private Phase phase;
    private WashRun run = new WashRun();
    private bool golden;
    private Color regularColor;

    private void Start()
    {
        plateHome = plate.position;
        overlayHome = scrubber.transform.position;
        plateScale = plate.localScale;
        plateRenderer = plate.GetComponent<SpriteRenderer>();
        regularColor = plateRenderer.color;
        hud = new WashHud(transform);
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
        round = new WashRound(Time.timeAsDouble);
        phase = Phase.Shift;
        hud.SetDaysUntilPayment(run.DaysLeft);
        hud.HideMenu();
        PreparePlate();
        scrubber.enabled = false;
        swapping = incoming = true;
        swapStart = Time.timeAsDouble - PulseDuration - swapDuration * 0.5;
        AnimateSwap(PulseDuration + swapDuration * 0.5f);
        hud.Show(round, WashRound.DurationSeconds);
    }

    private void Update()
    {
        if (phase != Phase.Shift)
        {
            var pointer = Pointer.current;
            bool clicked = pointer != null && pointer.press.wasPressedThisFrame &&
                hud.ActionContains(pointer.position.ReadValue());
            if (!clicked && Keyboard.current?.enterKey.wasPressedThisFrame != true)
                return;

            if (phase == Phase.Summary)
            {
                phase = Phase.Payment;
                hud.ShowPayment(run.Balance);
            }
            else
            {
                if (phase == Phase.Final)
                    run = new WashRun();
                BeginRound();
            }
            return;
        }

        double now = Time.timeAsDouble;
        int seconds = (int)Math.Ceiling(round.Remaining(now));
        hud.Show(round, seconds);
        if (seconds == 0)
        {
            run.FinishShift(round.EarningsInDollars);
            phase = run.Finished ? Phase.Final : Phase.Summary;
            hud.SetDaysUntilPayment(run.DaysLeft);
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
            float progress = (float)((now - rewardStart.Value) / 0.85);
            if (progress < 1f)
                hud.AnimateReward(progress, gameCamera.WorldToViewportPoint(plateHome));
            else
            {
                hud.HideReward();
                rewardStart = null;
            }
        }
    }

    private void CompletePlate()
    {
        if (phase != Phase.Shift || !round.TryCompletePlate(Time.timeAsDouble, golden))
            return;

        scrubber.enabled = false;
        swapping = true;
        incoming = false;
        swapStart = Time.timeAsDouble;
    }

    private void PreparePlate()
    {
        golden = UnityEngine.Random.Range(0, 100) == 0;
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
            hud.SetReward(round.LastPayment);
            PreparePlate();
            incoming = true;
            rewardStart = Time.timeAsDouble;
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
