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

    private const int ModerateValueChangeThreshold = 10;
    private const int MajorValueChangeThreshold = 20;
    private const float FocusedMaximumScale = 1.2f;
    private const float UnfocusedScale = 0.8f;
    private const float UnfocusedOpacity = 0.62f;
    private const float FocusTransitionSpeed = 11.0f;
    private const float FocusTransitionTolerance = 0.001f;

    protected static readonly Color GainPreviewColor = new("e0dbd1");
    protected static readonly Color LossPreviewColor = new("302b29");
    protected static readonly Color LossPreviewKeylineColor = new("b8ada1");
    protected static readonly Color UnderflowColor = new("d06a4f");
    protected static readonly Color OverchargeColor = new("68ad78");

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

    public static float CalculateUnderflowFraction(long value)
    {
        double underflow = value < 0 ? -(double)value : 0.0;
        return Mathf.Clamp((float)(underflow / 100.0), 0.0f, 1.0f);
    }

    public static float CalculateOverchargeFraction(long value)
    {
        return Mathf.Clamp((Math.Max(value, 100L) - 100L) / 100.0f, 0.0f, 1.0f);
    }

    public static int CalculateOverflowSegmentCount(long value, int segmentCount)
    {
        if (segmentCount <= 0)
        {
            return 0;
        }

        float overflow = Mathf.Max(
            CalculateUnderflowFraction(value),
            CalculateOverchargeFraction(value));
        return Mathf.CeilToInt(overflow * segmentCount);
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

    protected void DrawOverflow(
        Vector2 center,
        float radius,
        int segmentCount,
        long value,
        float width,
        float ringInset,
        float alpha)
    {
        float underflow = CalculateUnderflowFraction(value);
        float overcharge = CalculateOverchargeFraction(value);
        if (underflow <= 0.0f && overcharge <= 0.0f)
        {
            return;
        }

        bool increasing = overcharge > 0.0f;
        int filledSegments = CalculateOverflowSegmentCount(value, segmentCount);
        float overflowRadius = radius - ringInset;
        Color color = new(
            increasing ? OverchargeColor.R : UnderflowColor.R,
            increasing ? OverchargeColor.G : UnderflowColor.G,
            increasing ? OverchargeColor.B : UnderflowColor.B,
            alpha);
        for (int step = 0; step < filledSegments; step++)
        {
            int index = increasing ? segmentCount - 1 - step : step;
            Vector2 arc = CalculateSegmentArc(segmentCount, index, 1.0f, increasing);
            DrawArc(center, overflowRadius, arc.X, arc.Y, 12, color, width, true);
        }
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
