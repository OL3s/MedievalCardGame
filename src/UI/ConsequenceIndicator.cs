using Godot;
using MedievalCardGame.Application;

namespace MedievalCardGame.UI;

public enum ConsequenceFocusState
{
    Default,
    Focused,
    Unfocused,
}

public abstract partial class ConsequenceIndicator : Control
{
    protected const float RingArcLength = Mathf.Pi * 1.5f;
    protected const float RingArcStart = Mathf.Pi * 0.75f;
    protected const float SegmentGap = 0.08f;
    protected const float EndpointMarkerGap = 0.07f;
    protected const float EndpointMarkerLength = 0.22f;

    private const int ModerateValueChangeThreshold = 10;
    private const int MajorValueChangeThreshold = 20;
    private const float FocusedMaximumScale = 1.2f;
    private const float UnfocusedScale = 0.8f;
    private const float UnfocusedOpacity = 0.62f;
    private const float FocusTransitionSpeed = 11.0f;
    private const float FocusTransitionTolerance = 0.001f;

    protected static readonly Color GainPreviewColor = new("e0dbd1");
    protected static readonly Color LossPreviewColor = new("302b29");

    public ConsequenceFocusState FocusState { get; private set; }

    public override void _EnterTree()
    {
        Resized += UpdatePivot;
        UpdatePivot();
        UpdateFocusLayer();
        SetProcess(true);
    }

    public override void _ExitTree()
    {
        Resized -= UpdatePivot;
    }

    public override void _Process(double delta)
    {
        if (GameSettings.ReduceMotion)
        {
            SnapFocusTransition();
            return;
        }

        float targetScale = GetTargetScale();
        float targetOpacity = GetTargetOpacity();
        float transitionWeight = 1.0f - Mathf.Exp(-FocusTransitionSpeed * (float)delta);
        Scale = Scale.Lerp(Vector2.One * targetScale, transitionWeight);
        Modulate = new Color(
            1.0f,
            1.0f,
            1.0f,
            Mathf.Lerp(Modulate.A, targetOpacity, transitionWeight));

        if (Mathf.Abs(Scale.X - targetScale) <= FocusTransitionTolerance
            && Mathf.Abs(Modulate.A - targetOpacity) <= FocusTransitionTolerance)
        {
            SnapFocusTransition();
        }
    }

    public static int CalculateConsequenceMagnitude(int delta)
    {
        long absoluteDelta = Math.Abs((long)delta);
        return absoluteDelta switch
        {
            0 => 0,
            < ModerateValueChangeThreshold => 1,
            < MajorValueChangeThreshold => 2,
            _ => 3,
        };
    }

    public static float CalculateConsequenceAlpha(int delta)
    {
        return CalculateConsequenceMagnitude(delta) switch
        {
            0 => 0.0f,
            1 => 0.42f,
            2 => 0.57f,
            _ => 0.72f,
        };
    }

    public static float CalculateConsequenceFraction(int delta)
    {
        return CalculateConsequenceMagnitude(delta) / 3.0f;
    }

    public void SetFocusState(ConsequenceFocusState state)
    {
        FocusState = state;
        UpdatePivot();
        UpdateFocusLayer();
        if (GameSettings.ReduceMotion)
        {
            SnapFocusTransition();
        }
        else
        {
            SetProcess(true);
        }
    }

    public void SnapFocusTransition()
    {
        float scale = GetTargetScale();
        Scale = Vector2.One * scale;
        Modulate = new Color(1.0f, 1.0f, 1.0f, GetTargetOpacity());
        UpdateFocusLayer();
        SetProcess(false);
    }

    protected void SetConsequenceActive(bool active)
    {
        SetFocusState(active
            ? ConsequenceFocusState.Focused
            : ConsequenceFocusState.Default);
    }

    protected static Vector2 CalculateSegmentArc(
        int segmentCount,
        int index,
        float fraction,
        bool increasing)
    {
        float segmentLength = (RingArcLength - SegmentGap * (segmentCount - 1))
            / segmentCount;
        float segmentStart = RingArcStart + index * (segmentLength + SegmentGap);
        float previewLength = segmentLength * Mathf.Clamp(fraction, 0.0f, 1.0f);
        float previewStart = increasing
            ? segmentStart
            : segmentStart + segmentLength - previewLength;
        return new Vector2(previewStart, previewStart + previewLength);
    }

    protected static Vector2 CalculateEndpointArc(bool increasing, float fraction)
    {
        float edge = increasing ? RingArcStart + RingArcLength : RingArcStart;
        float markerLength = EndpointMarkerLength * Mathf.Clamp(fraction, 0.0f, 1.0f);
        float markerStart = increasing
            ? edge + EndpointMarkerGap
            : edge - EndpointMarkerGap - markerLength;
        return new Vector2(markerStart, markerStart + markerLength);
    }

    private void UpdatePivot()
    {
        PivotOffset = Size / 2.0f;
    }

    private float GetTargetScale()
    {
        return FocusState switch
        {
            ConsequenceFocusState.Focused => FocusedMaximumScale,
            ConsequenceFocusState.Unfocused => UnfocusedScale,
            _ => 1.0f,
        };
    }

    private float GetTargetOpacity()
    {
        return FocusState == ConsequenceFocusState.Unfocused
            ? UnfocusedOpacity
            : 1.0f;
    }

    private void UpdateFocusLayer()
    {
        ZIndex = FocusState == ConsequenceFocusState.Focused ? 1 : 0;
    }
}
